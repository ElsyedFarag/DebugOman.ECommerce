using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Data;
using DebugOman.Infrastructure.Payments.Thawani;
using DebugOman.Infrastructure.Services;
using DebugOman.Application.Services;

namespace DebugOman.Web.WebHooks
{
    [ApiController]
    [Route("api/webhook")]
    public class WebhookController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly ILogger<WebhookController> _logger;
        private readonly IConfiguration _configuration;

        public WebhookController(
            ApplicationDbContext dbContext,
            ILogger<WebhookController> logger,
            IConfiguration configuration)
        {
            _dbContext = dbContext;
            _logger = logger;
            _configuration = configuration;
        }

        [HttpPost("thawani")]
        public async Task<IActionResult> ThawaniWebhook()
        {
            string body = "";
            string? eventType = null;

            try
            {
                using (var reader = new StreamReader(Request.Body))
                {
                    body = await reader.ReadToEndAsync();
                }

                _logger.LogInformation("Raw webhook body: {Body}", body?.Length > 1000 ? body[..1000] : body);

                if (Request.Headers.TryGetValue("thawani-signature", out var signature) && !string.IsNullOrEmpty(signature))
                {
                    var timestamp = Request.Headers["thawani-timestamp"].ToString();
                    var webhookSecret = _configuration["Thawani:WebhookSecret"];

                    if (!string.IsNullOrEmpty(webhookSecret) && !string.IsNullOrEmpty(timestamp))
                    {
                        if (!WebhookSignatureService.VerifySignature(body, timestamp, signature!, webhookSecret))
                        {
                            _logger.LogWarning("Invalid webhook signature - request may be fraudulent");
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(body))
                {
                    _logger.LogInformation("Empty webhook body received - accepted");
                    return Ok(new { received = true });
                }

                using var jsonDoc = JsonDocument.Parse(body);
                var root = jsonDoc.RootElement;
                eventType = root.TryGetProperty("event_type", out var et) ? et.GetString() : "unknown";

                _logger.LogInformation("Processing webhook event: {EventType}", eventType);

                // ✅ معالجة حسب نوع الحدث
                switch (eventType?.ToLower())
                {
                    case "checkout.completed":
                        await HandleCheckoutCompleted(root);
                        break;

                    case "payment.succeeded":
                        await HandlePaymentSucceeded(root);
                        break;

                    case "payment.failed":
                        await HandlePaymentFailed(root);
                        break;

                    case "checkout.created":
                        _logger.LogInformation("Checkout created event - session initialized");
                        break;

                    case "payment.pending":
                        _logger.LogInformation("Payment pending - awaiting completion");
                        break;

                    default:
                        _logger.LogInformation("Unhandled event type: {EventType}", eventType);
                        break;
                }

                return Ok(new { received = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Webhook processing failed for event: {EventType}", eventType);
                return Ok(new { received = true, error = "Processed with error" });
            }
        }

        private async Task HandleCheckoutCompleted(JsonElement root)
        {
            try
            {
                string? sessionId = null;
                string? invoiceNumber = null;

                if (root.TryGetProperty("data", out var data))
                {
                    sessionId = data.TryGetProperty("session_id", out var sid) ? sid.GetString() : null;
                    invoiceNumber = data.TryGetProperty("invoice", out var inv) ? inv.GetString() : null;
                }

                if (string.IsNullOrEmpty(sessionId))
                {
                    _logger.LogWarning("No session_id found in checkout.completed webhook");
                    return;
                }

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                            .ThenInclude(o => o!.OrderLines)
                                .ThenInclude(ol => ol.Product)
                                    .ThenInclude(p => p!.Inventories)
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                            .ThenInclude(o => o!.OrderLines)
                                .ThenInclude(ol => ol.Product)
                                    .ThenInclude(p => p!.Variants)
                    .FirstOrDefaultAsync(p => p.TransactionId == sessionId);

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found for session_id: {SessionId}", sessionId);
                    return;
                }

                if (payment.Status != PaymentStatus.Paid)
                {
                    using var dbTransaction = await _dbContext.Database.BeginTransactionAsync();

                    try
                    {
                        var oldStatus = payment.Status;
                        payment.Status = PaymentStatus.Paid;
                        payment.UpdatedAt = DateTime.UtcNow;
                        payment.PaymentDate = DateTime.UtcNow;
                        payment.Notes = $"Payment confirmed via checkout.completed webhook at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";


                        var transaction = new PaymentTransaction
                        {
                            PaymentId = payment.Id,
                            TransactionType = "Webhook",
                            GatewayTransactionId = sessionId,
                            GatewayResponse = $"checkout.completed event received",
                            Amount = payment.Amount,
                            Status = "Paid",
                            CreatedAt = DateTime.UtcNow
                        };
                        await _dbContext.PaymentTransactions.AddAsync(transaction);

                        if (payment.Invoice != null)
                        {
                            payment.Invoice.PaidAmount += payment.Amount;
                            payment.Invoice.PaymentStatus = payment.Invoice.PaidAmount >= payment.Invoice.TotalAmount
                                ? PaymentStatus.Paid
                                : PaymentStatus.Partial;
                            payment.Invoice.UpdatedAt = DateTime.UtcNow;
                            payment.Invoice.Status = InvoiceStatus.Paid;

                            if (payment.Invoice.PaidAmount >= payment.Invoice.TotalAmount)
                                payment.Invoice.PaidAt = DateTime.UtcNow;

                            if (payment.Invoice.Order != null)
                            {
                                var order = payment.Invoice.Order;
                                var oldOrderStatus = order.Status;
                                order.PaymentStatus = PaymentStatus.Paid;
                                order.Status = OrderStatus.Processing;
                                order.UpdatedAt = DateTime.UtcNow;

                                await DeductStockForOrder(order);

                                await ReleaseReservations(order);
                            }
                        }

                        await _dbContext.SaveChangesAsync();
                        await dbTransaction.CommitAsync();

                        _logger.LogInformation("✅ Payment confirmed and stock deducted via checkout.completed for PaymentId: {PaymentId}",
                            payment.Id);
                    }
                    catch (Exception ex)
                    {
                        await dbTransaction.RollbackAsync();
                        _logger.LogError(ex, "Error processing checkout.completed webhook");
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling checkout.completed webhook");
            }
        }

        private async Task HandlePaymentSucceeded(JsonElement root)
        {
            try
            {
                string? paymentId = null;
                string? checkoutInvoice = null;

                if (root.TryGetProperty("data", out var data))
                {
                    paymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;
                    checkoutInvoice = data.TryGetProperty("checkout_invoice", out var inv) ? inv.GetString() : null;
                }

                if (string.IsNullOrEmpty(paymentId))
                {
                    _logger.LogWarning("No payment_id found in payment.succeeded webhook");
                    return;
                }

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                            .ThenInclude(o => o!.OrderLines)
                                .ThenInclude(ol => ol.Product)
                                    .ThenInclude(p => p!.Inventories)
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                            .ThenInclude(o => o!.OrderLines)
                                .ThenInclude(ol => ol.Product)
                                    .ThenInclude(p => p!.Variants)
                    .FirstOrDefaultAsync(p => p.GatewayPaymentId == paymentId);

                if (payment == null && !string.IsNullOrEmpty(checkoutInvoice))
                {
                    payment = await _dbContext.Payments
                        .Include(p => p.Invoice)
                            .ThenInclude(i => i!.Order)
                                .ThenInclude(o => o!.OrderLines)
                                    .ThenInclude(ol => ol.Product)
                                        .ThenInclude(p => p!.Inventories)
                        .FirstOrDefaultAsync(p => p.ReferenceNumber == checkoutInvoice);

                    if (payment != null)
                    {
                        _logger.LogInformation("Found payment by ReferenceNumber: {InvoiceNumber}", checkoutInvoice);
                        payment.GatewayPaymentId = paymentId;
                    }
                }

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found for payment_id: {PaymentId}", paymentId);
                    return;
                }

                if (payment.Status != PaymentStatus.Paid)
                {
                    using var dbTransaction = await _dbContext.Database.BeginTransactionAsync();

                    try
                    {
                        var oldStatus = payment.Status;
                        payment.Status = PaymentStatus.Paid;
                        payment.UpdatedAt = DateTime.UtcNow;
                        payment.PaymentDate = DateTime.UtcNow;
                        payment.Notes = $"Payment confirmed via payment.succeeded webhook at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";


                        var transaction = new PaymentTransaction
                        {
                            PaymentId = payment.Id,
                            TransactionType = "Webhook",
                            GatewayTransactionId = paymentId,
                            GatewayResponse = $"payment.succeeded event received",
                            Amount = payment.Amount,
                            Status = "Paid",
                            CreatedAt = DateTime.UtcNow
                        };
                        await _dbContext.PaymentTransactions.AddAsync(transaction);

                        if (payment.Invoice != null)
                        {
                            payment.Invoice.PaidAmount += payment.Amount;
                            payment.Invoice.PaymentStatus = payment.Invoice.PaidAmount >= payment.Invoice.TotalAmount
                                ? PaymentStatus.Paid
                                : PaymentStatus.Partial;
                            payment.Invoice.UpdatedAt = DateTime.UtcNow;
                            payment.Invoice.Status = InvoiceStatus.Paid;

                            if (payment.Invoice.PaidAmount >= payment.Invoice.TotalAmount)
                                payment.Invoice.PaidAt = DateTime.UtcNow;

                            if (payment.Invoice.Order != null)
                            {
                                var order = payment.Invoice.Order;
                                var oldOrderStatus = order.Status;
                                order.PaymentStatus = PaymentStatus.Paid;
                                order.Status = OrderStatus.Processing;
                                order.UpdatedAt = DateTime.UtcNow;


                                await DeductStockForOrder(order);
                                await ReleaseReservations(order);
                            }
                        }

                        await _dbContext.SaveChangesAsync();
                        await dbTransaction.CommitAsync();

                        _logger.LogInformation("✅ Payment confirmed via payment.succeeded for PaymentId: {PaymentId}",
                            payment.Id);
                    }
                    catch (Exception ex)
                    {
                        await dbTransaction.RollbackAsync();
                        _logger.LogError(ex, "Error processing payment.succeeded webhook");
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling payment.succeeded webhook");
            }
        }

        private async Task HandlePaymentFailed(JsonElement root)
        {
            try
            {
                string? paymentId = null;
                string? reason = null;

                if (root.TryGetProperty("data", out var data))
                {
                    paymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;
                    reason = data.TryGetProperty("reason", out var r) ? r.GetString() : null;
                }

                if (string.IsNullOrEmpty(paymentId))
                {
                    _logger.LogWarning("No payment_id found in payment.failed webhook");
                    return;
                }

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                    .FirstOrDefaultAsync(p => p.GatewayPaymentId == paymentId);

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found for payment_id: {PaymentId}", paymentId);
                    return;
                }

                if (payment.Status != PaymentStatus.Failed)
                {
                    var oldStatus = payment.Status;
                    payment.Status = PaymentStatus.Failed;
                    payment.UpdatedAt = DateTime.UtcNow;
                    payment.Notes = $"Payment failed - Reason: {reason ?? "Unknown"}";


                    var transaction = new PaymentTransaction
                    {
                        PaymentId = payment.Id,
                        TransactionType = "Webhook",
                        GatewayTransactionId = paymentId,
                        GatewayResponse = $"Payment failed: {reason}",
                        Amount = payment.Amount,
                        Status = "Failed",
                        ErrorMessage = reason,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _dbContext.PaymentTransactions.AddAsync(transaction);

                    if (payment.Invoice?.Order != null)
                    {
                        var order = payment.Invoice.Order;
                        var oldOrderStatus = order.Status;
                        order.PaymentStatus = PaymentStatus.Failed;
                        order.Status = OrderStatus.Cancelled;
                        order.UpdatedAt = DateTime.UtcNow;


                        await ReleaseReservations(order);
                    }

                    await _dbContext.SaveChangesAsync();
                    _logger.LogWarning("Payment failed for PaymentId: {PaymentId}, Reason: {Reason}", payment.Id, reason);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling payment.failed webhook");
            }
        }

        private async Task DeductStockForOrder(Order order)
        {
            if (order?.OrderLines == null || !order.OrderLines.Any())
            {
                _logger.LogWarning("No order lines found for order {OrderId}", order?.Id);
                return;
            }

            _logger.LogInformation("Starting stock deduction for order {OrderId}", order.Id);

            foreach (var orderLine in order.OrderLines)
            {
                var product = await _dbContext.Products
                    .Include(p => p.Inventories)
                    .FirstOrDefaultAsync(p => p.Id == orderLine.ProductId);

                if (product == null)
                {
                    _logger.LogWarning("Product {ProductId} not found", orderLine.ProductId);
                    continue;
                }

                if (orderLine.VariantId.HasValue && orderLine.VariantId.Value > 0)
                {
                    var variant = await _dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.Id == orderLine.VariantId.Value);

                    if (variant != null)
                    {
                        if (variant.Quantity < orderLine.Quantity)
                        {
                            _logger.LogWarning("Insufficient stock for variant {VariantId}. Available: {Available}, Required: {Required}",
                                variant.Id, variant.Quantity, orderLine.Quantity);
                            throw new InvalidOperationException($"Insufficient stock for variant {variant.Sku}");
                        }

                        variant.Quantity -= orderLine.Quantity;
                        variant.UpdatedAt = DateTime.UtcNow;

                        var movement = new InventoryMovement
                        {
                            ProductId = product.Id,
                            Quantity = orderLine.Quantity,
                            MovementType = "Sale_Variant",
                            Reference = $"Order_{order.OrderNumber}",
                            Reason = $"Payment confirmed - Variant {variant.Sku} deducted",
                            MovementDate = DateTime.UtcNow,
                            CreatedBy = "Webhook"
                        };
                        await _dbContext.InventoryMovements.AddAsync(movement);

                    }
                }
                else if (product.Inventories != null && product.Inventories.Any())
                {
                    var inventory = product.Inventories.First();

                    if (inventory.AvailableQuantity < orderLine.Quantity)
                    {
                        _logger.LogWarning("Insufficient stock for product {ProductId}. Available: {Available}, Required: {Required}",
                            product.Id, inventory.AvailableQuantity, orderLine.Quantity);
                        throw new InvalidOperationException($"Insufficient stock for product {product.Name}");
                    }

                    inventory.Quantity -= orderLine.Quantity;
                    inventory.SoldQuantity += orderLine.Quantity;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    inventory.UpdateStockStatus();

                    var movement = new InventoryMovement
                    {
                        ProductId = product.Id,
                        Quantity = orderLine.Quantity,
                        MovementType = "Sale",
                        Reference = $"Order_{order.OrderNumber}",
                        Reason = $"Payment confirmed - Stock deducted",
                        MovementDate = DateTime.UtcNow,
                        CreatedBy = "Webhook"
                    };
                    await _dbContext.InventoryMovements.AddAsync(movement);

                    var inventorySale = new InventorySale
                    {
                        ProductId = product.Id,
                        Quantity = orderLine.Quantity,
                        OrderReference = order.OrderNumber,
                        SaleDate = DateTime.UtcNow
                    };
                    await _dbContext.InventorySales.AddAsync(inventorySale);

                }
            }

            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Stock deduction completed for order {OrderId}", order.Id);
        }

        private async Task ReleaseReservations(Order order)
        {
            try
            {
                var reservations = await _dbContext.InventoryReservations
                    .Where(r => r.Reference == $"Order_{order.OrderNumber}" && !r.IsReleased)
                    .ToListAsync();

                foreach (var reservation in reservations)
                {
                    reservation.IsReleased = true;
                    reservation.ReleasedAt = DateTime.UtcNow;
                }

                if (reservations.Any())
                {
                    await _dbContext.SaveChangesAsync();
                    _logger.LogInformation("Released {Count} reservations for order {OrderNumber}",
                        reservations.Count, order.OrderNumber);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing reservations for order {OrderNumber}", order.OrderNumber);
            }
        }
    }
}