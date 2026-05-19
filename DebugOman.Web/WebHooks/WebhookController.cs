using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Persistence;
using DebugOman.Infrastructure.Payments.Thawani;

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

                // التحقق من التوقيع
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

                switch (eventType?.ToLower())
                {
                    case "checkout.created":
                        await HandleCheckoutCreated(root);
                        break;
                    case "checkout.completed":
                        await HandleCheckoutCompleted(root);
                        break;
                    case "payment.succeeded":
                        await HandlePaymentSucceeded(root);
                        break;
                    case "payment.failed":
                        await HandlePaymentFailed(root);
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

        private async Task HandleCheckoutCreated(JsonElement root)
        {
            try
            {
                if (root.TryGetProperty("data", out var data))
                {
                    var sessionId = data.TryGetProperty("session_id", out var sid) ? sid.GetString() : null;
                    var clientReferenceId = data.TryGetProperty("client_reference_id", out var crId) ? crId.GetString() : null;
                    var invoice = data.TryGetProperty("invoice", out var inv) ? inv.GetString() : null;

                    _logger.LogInformation("Checkout session created - SessionId: {SessionId}, ClientReference: {ClientReference}, Invoice: {Invoice}",
                        sessionId, clientReferenceId, invoice);

                    // يمكن تحديث الـ Payment هنا مع session_id كمرجع
                    if (!string.IsNullOrEmpty(clientReferenceId))
                    {
                        var payment = await _dbContext.Payments
                            .FirstOrDefaultAsync(p => p.ReferenceNumber == clientReferenceId);

                        if (payment != null && string.IsNullOrEmpty(payment.TransactionId))
                        {
                            payment.TransactionId = sessionId;
                            payment.UpdatedAt = DateTime.UtcNow;
                            await _dbContext.SaveChangesAsync();
                            _logger.LogInformation("Updated payment {PaymentId} with session_id {SessionId}", payment.Id, sessionId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling checkout.created webhook");
            }
        }

        private async Task HandleCheckoutCompleted(JsonElement root)
        {
            try
            {
                if (root.TryGetProperty("data", out var data))
                {
                    var sessionId = data.TryGetProperty("session_id", out var sid) ? sid.GetString() : null;
                    var paymentStatus = data.TryGetProperty("payment_status", out var ps) ? ps.GetString() : null;
                    var invoice = data.TryGetProperty("invoice", out var inv) ? inv.GetString() : null;

                    _logger.LogInformation("Checkout completed - SessionId: {SessionId}, PaymentStatus: {PaymentStatus}, Invoice: {Invoice}",
                        sessionId, paymentStatus, invoice);

                    // checkout.completed يعني اكتملت الجلسة، لكن قد لا يكون الدفع تم بعد
                    // ننتظر payment.succeeded للتأكيد النهائي
                    if (paymentStatus == "paid")
                    {
                        // إذا كان الدفع مدفوع حسب الجلسة، نبحث عن الـ payment
                        var payment = await _dbContext.Payments
                            .FirstOrDefaultAsync(p => p.TransactionId == sessionId);

                        if (payment != null && payment.Status != PaymentStatus.Paid)
                        {
                            _logger.LogInformation("Checkout completed with paid status for payment {PaymentId}, but waiting for payment.succeeded webhook", payment.Id);
                        }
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
                string? maskedCard = null;
                string? cardType = null;
                decimal amount = 0;

                if (root.TryGetProperty("data", out var data))
                {
                    paymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;
                    checkoutInvoice = data.TryGetProperty("checkout_invoice", out var ci) ? ci.GetString() : null;
                    maskedCard = data.TryGetProperty("masked_card", out var mc) ? mc.GetString() : null;
                    cardType = data.TryGetProperty("card_type", out var ct) ? ct.GetString() : null;
                    amount = data.TryGetProperty("amount", out var amt) ? amt.GetDecimal() : 0;
                }

                if (string.IsNullOrEmpty(paymentId))
                {
                    _logger.LogWarning("No payment_id found in payment.succeeded webhook");
                    return;
                }

                _logger.LogInformation("Processing payment.succeeded - PaymentId: {PaymentId}, CheckoutInvoice: {CheckoutInvoice}, Amount: {Amount}",
                    paymentId, checkoutInvoice, amount);

                // البحث عن الدفع باستخدام GatewayPaymentId
                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                            .ThenInclude(o => o!.OrderLines)
                    .FirstOrDefaultAsync(p => p.GatewayPaymentId == paymentId);

                if (payment == null && !string.IsNullOrEmpty(checkoutInvoice))
                {
                    payment = await _dbContext.Payments
                        .Include(p => p.Invoice)
                            .ThenInclude(i => i!.Order)
                                .ThenInclude(o => o!.OrderLines)
                        .FirstOrDefaultAsync(p => p.ReferenceNumber == checkoutInvoice);
                }

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found for payment_id: {PaymentId} or checkout_invoice: {CheckoutInvoice}",
                        paymentId, checkoutInvoice);
                    return;
                }

                if (payment.Status != PaymentStatus.Paid)
                {
                    using var dbTransaction = await _dbContext.Database.BeginTransactionAsync();

                    try
                    {
                        payment.Status = PaymentStatus.Paid;
                        payment.UpdatedAt = DateTime.UtcNow;
                        payment.PaymentDate = DateTime.UtcNow;
                        payment.GatewayPaymentId = paymentId;

                        var transaction = new PaymentTransaction
                        {
                            PaymentId = payment.Id,
                            TransactionType = "Webhook",
                            GatewayTransactionId = paymentId,
                            GatewayResponse = JsonSerializer.Serialize(new
                            {
                                event_type = "payment.succeeded",
                                masked_card = maskedCard,
                                card_type = cardType
                            }),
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
                                order.PaymentStatus = PaymentStatus.Paid;
                                order.Status = OrderStatus.Processing;
                                order.UpdatedAt = DateTime.UtcNow;

                                await ConfirmOrderStock(order);
                            }
                        }

                        await _dbContext.SaveChangesAsync();
                        await dbTransaction.CommitAsync();

                        _logger.LogInformation("✅ Payment confirmed for PaymentId: {PaymentId} with GatewayPaymentId: {GatewayPaymentId}",
                            payment.Id, paymentId);
                    }
                    catch (Exception ex)
                    {
                        await dbTransaction.RollbackAsync();
                        _logger.LogError(ex, "Error processing payment.succeeded webhook");
                        throw;
                    }
                }
                else
                {
                    _logger.LogInformation("Payment {PaymentId} already marked as paid", payment.Id);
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
                string? checkoutInvoice = null;

                if (root.TryGetProperty("data", out var data))
                {
                    paymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;
                    reason = data.TryGetProperty("reason", out var r) ? r.GetString() : null;
                    checkoutInvoice = data.TryGetProperty("checkout_invoice", out var ci) ? ci.GetString() : null;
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

                if (payment == null && !string.IsNullOrEmpty(checkoutInvoice))
                {
                    payment = await _dbContext.Payments
                        .Include(p => p.Invoice)
                            .ThenInclude(i => i!.Order)
                        .FirstOrDefaultAsync(p => p.ReferenceNumber == checkoutInvoice);
                }

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found for payment_id: {PaymentId} or checkout_invoice: {CheckoutInvoice}",
                        paymentId, checkoutInvoice);
                    return;
                }

                if (payment.Status != PaymentStatus.Failed)
                {
                    payment.Status = PaymentStatus.Failed;
                    payment.UpdatedAt = DateTime.UtcNow;

                    var transaction = new PaymentTransaction
                    {
                        PaymentId = payment.Id,
                        TransactionType = "Webhook",
                        GatewayTransactionId = paymentId,
                        GatewayResponse = $"payment.failed: {reason}",
                        Amount = payment.Amount,
                        Status = "Failed",
                        CreatedAt = DateTime.UtcNow
                    };
                    await _dbContext.PaymentTransactions.AddAsync(transaction);

                    if (payment.Invoice?.Order != null)
                    {
                        var order = payment.Invoice.Order;
                        order.PaymentStatus = PaymentStatus.Failed;
                        order.Status = OrderStatus.Cancelled;
                        order.UpdatedAt = DateTime.UtcNow;

                        //await ReleaseOrderReservations(order);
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

        private async Task ConfirmOrderStock(Order order)
        {
            foreach (var orderLine in order.OrderLines)
            {
                var inventory = await _dbContext.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == orderLine.ProductId);

                if (inventory != null)
                {
                    inventory.ConfirmReservation(orderLine.Quantity);

                    var movement = new InventoryMovement
                    {
                        ProductId = orderLine.ProductId,
                        Quantity = orderLine.Quantity,
                        MovementType = "Sale",
                        Reference = $"Order_{order.OrderNumber}",
                        Reason = $"Payment confirmed - Order {order.OrderNumber}",
                        MovementDate = DateTime.UtcNow,
                        CreatedBy = "Webhook"
                    };
                    await _dbContext.InventoryMovements.AddAsync(movement);

                    var sale = new InventorySale
                    {
                        ProductId = orderLine.ProductId,
                        Quantity = orderLine.Quantity,
                        OrderReference = order.OrderNumber,
                        SaleDate = DateTime.UtcNow
                    };
                    await _dbContext.InventorySales.AddAsync(sale);
                }

                if (orderLine.VariantId.HasValue && orderLine.VariantId.Value > 0)
                {
                    var variant = await _dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.Id == orderLine.VariantId.Value);

                    if (variant != null)
                    {
                        variant.Quantity -= orderLine.Quantity;
                        variant.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Stock confirmed for order {OrderNumber}", order.OrderNumber);
        }

        private async Task ReleaseOrderReservations(Order order)
        {
            var reservations = await _dbContext.InventoryReservations
                .Where(r => r.Reference == $"Order_{order.OrderNumber}" && !r.IsReleased)
                .ToListAsync();

            foreach (var reservation in reservations)
            {
                var inventory = await _dbContext.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == reservation.ProductId);

                if (inventory != null)
                {
                    inventory.ReleaseReservation(reservation.Quantity);
                }

                reservation.Release();
            }

            foreach (var orderLine in order.OrderLines)
            {
                if (orderLine.VariantId.HasValue && orderLine.VariantId.Value > 0)
                {
                    var variant = await _dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.Id == orderLine.VariantId.Value);

                    if (variant != null)
                    {
                        variant.Quantity += orderLine.Quantity;
                        variant.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            if (reservations.Any())
            {
                await _dbContext.SaveChangesAsync();
                _logger.LogInformation("Released {Count} reservations for order {OrderNumber}",
                    reservations.Count, order.OrderNumber);
            }
        }
    }
}