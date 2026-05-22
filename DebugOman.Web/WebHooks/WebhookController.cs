using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Persistence;
using DebugOman.Infrastructure.Payments.Thawani;
using DebugOman.Application.Interfaces;

namespace DebugOman.Web.WebHooks
{
    [ApiController]
    [Route("api/webhook")]
    public class WebhookController(
        ApplicationDbContext dbContext,
        ILogger<WebhookController> logger,
        IConfiguration configuration,
        IOrderNotificationService orderNotificationService) : ControllerBase
    {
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

                logger.LogInformation("Raw webhook body: {Body}", body?.Length > 1000 ? body[..1000] : body);

                if (Request.Headers.TryGetValue("thawani-signature", out var signature) && !string.IsNullOrEmpty(signature))
                {
                    var timestamp = Request.Headers["thawani-timestamp"].ToString();
                    var webhookSecret = configuration["Thawani:WebhookSecret"];

                    if (!string.IsNullOrEmpty(webhookSecret) && !string.IsNullOrEmpty(timestamp))
                    {
                        if (!WebhookSignatureService.VerifySignature(body, timestamp, signature!, webhookSecret))
                        {
                            logger.LogWarning("Invalid webhook signature - request may be fraudulent");
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(body))
                {
                    logger.LogInformation("Empty webhook body received - accepted");
                    return Ok(new { received = true });
                }

                using var jsonDoc = JsonDocument.Parse(body);
                var root = jsonDoc.RootElement;
                eventType = root.TryGetProperty("event_type", out var et) ? et.GetString() : "unknown";

                logger.LogInformation("Processing webhook event: {EventType}", eventType);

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
                        logger.LogInformation("Payment pending - awaiting completion");
                        break;
                    default:
                        logger.LogInformation("Unhandled event type: {EventType}", eventType);
                        break;
                }

                return Ok(new { received = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Webhook processing failed for event: {EventType}", eventType);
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

                    logger.LogInformation("Checkout session created - SessionId: {SessionId}, ClientReference: {ClientReference}, Invoice: {Invoice}",
                        sessionId, clientReferenceId, invoice);

                    if (!string.IsNullOrEmpty(clientReferenceId))
                    {
                        var payment = await dbContext.Payments
                            .FirstOrDefaultAsync(p => p.ReferenceNumber == clientReferenceId);

                        if (payment != null && string.IsNullOrEmpty(payment.TransactionId))
                        {
                            payment.TransactionId = sessionId;
                            payment.UpdatedAt = DateTime.UtcNow;
                            await dbContext.SaveChangesAsync();
                            logger.LogInformation("Updated payment {PaymentId} with session_id {SessionId}", payment.Id, sessionId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling checkout.created webhook");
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

                    logger.LogInformation("Checkout completed - SessionId: {SessionId}, PaymentStatus: {PaymentStatus}, Invoice: {Invoice}",
                        sessionId, paymentStatus, invoice);

                    if (paymentStatus == "paid")
                    {
                        var payment = await dbContext.Payments
                            .FirstOrDefaultAsync(p => p.TransactionId == sessionId);

                        if (payment != null && payment.Status != PaymentStatus.Paid)
                        {
                            logger.LogInformation("Checkout completed with paid status for payment {PaymentId}, but waiting for payment.succeeded webhook", payment.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling checkout.completed webhook");
            }
        }

        private async Task HandlePaymentSucceeded(JsonElement root)
        {
            OrderStatus oldStatus = OrderStatus.Pending;
            OrderStatus newStatus = OrderStatus.Processing;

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
                    logger.LogWarning("No payment_id found in payment.succeeded webhook");
                    return;
                }

                logger.LogInformation("Processing payment.succeeded - PaymentId: {PaymentId}, CheckoutInvoice: {CheckoutInvoice}, Amount: {Amount}",
                    paymentId, checkoutInvoice, amount);

                var payment = await dbContext.Payments
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                            .ThenInclude(o => o!.OrderLines)
                    .FirstOrDefaultAsync(p => p.GatewayPaymentId == paymentId);

                if (payment == null && !string.IsNullOrEmpty(checkoutInvoice))
                {
                    payment = await dbContext.Payments
                        .Include(p => p.Invoice)
                            .ThenInclude(i => i!.Order)
                                .ThenInclude(o => o!.OrderLines)
                        .FirstOrDefaultAsync(p => p.ReferenceNumber == checkoutInvoice);
                }

                if (payment == null)
                {
                    logger.LogWarning("Payment not found for payment_id: {PaymentId} or checkout_invoice: {CheckoutInvoice}",
                        paymentId, checkoutInvoice);
                    return;
                }

                if (payment.Status != PaymentStatus.Paid)
                {
                    if (payment.Invoice?.Order != null)
                    {
                        oldStatus = payment.Invoice.Order.Status;
                    }

                    using var dbTransaction = await dbContext.Database.BeginTransactionAsync();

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
                        await dbContext.PaymentTransactions.AddAsync(transaction);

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

                        await dbContext.SaveChangesAsync();
                        await dbTransaction.CommitAsync();

                        logger.LogInformation("✅ Payment confirmed for PaymentId: {PaymentId} with GatewayPaymentId: {GatewayPaymentId}",
                            payment.Id, paymentId);

                        if (payment.Invoice?.Order != null)
                        {
                            try
                            {
                                await orderNotificationService.SendOrderStatusChangedNotificationAsync(
                                    payment.Invoice.Order,
                                    oldStatus,
                                    newStatus);

                                logger.LogInformation("✅ Order status notification email sent for order {OrderNumber}",
                                    payment.Invoice.Order.OrderNumber);
                            }
                            catch (Exception emailEx)
                            {
                                logger.LogError(emailEx, "Failed to send order status notification email for order {OrderNumber}",
                                    payment.Invoice.Order.OrderNumber);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        await dbTransaction.RollbackAsync();
                        logger.LogError(ex, "Error processing payment.succeeded webhook");
                        throw;
                    }
                }
                else
                {
                    logger.LogInformation("Payment {PaymentId} already marked as paid", payment.Id);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling payment.succeeded webhook");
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
                    logger.LogWarning("No payment_id found in payment.failed webhook");
                    return;
                }

                var payment = await dbContext.Payments
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Order)
                    .FirstOrDefaultAsync(p => p.GatewayPaymentId == paymentId);

                if (payment == null && !string.IsNullOrEmpty(checkoutInvoice))
                {
                    payment = await dbContext.Payments
                        .Include(p => p.Invoice)
                            .ThenInclude(i => i!.Order)
                        .FirstOrDefaultAsync(p => p.ReferenceNumber == checkoutInvoice);
                }

                if (payment == null)
                {
                    logger.LogWarning("Payment not found for payment_id: {PaymentId} or checkout_invoice: {CheckoutInvoice}",
                        paymentId, checkoutInvoice);
                    return;
                }

                if (payment.Status != PaymentStatus.Failed)
                {
                    OrderStatus oldStatus = payment.Invoice?.Order?.Status ?? OrderStatus.Pending;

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
                    await dbContext.PaymentTransactions.AddAsync(transaction);

                    if (payment.Invoice?.Order != null)
                    {
                        var order = payment.Invoice.Order;
                        order.PaymentStatus = PaymentStatus.Failed;
                        order.Status = OrderStatus.Cancelled;
                        order.UpdatedAt = DateTime.UtcNow;

                        try
                        {
                            await orderNotificationService.SendOrderStatusChangedNotificationAsync(
                                order,
                                oldStatus,
                                OrderStatus.Cancelled);

                            logger.LogInformation("✅ Payment failure notification email sent for order {OrderNumber}",
                                order.OrderNumber);
                        }
                        catch (Exception emailEx)
                        {
                            logger.LogError(emailEx, "Failed to send payment failure notification email for order {OrderNumber}",
                                order.OrderNumber);
                        }
                    }

                    await dbContext.SaveChangesAsync();
                    logger.LogWarning("Payment failed for PaymentId: {PaymentId}, Reason: {Reason}", payment.Id, reason);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling payment.failed webhook");
            }
        }

        private async Task ConfirmOrderStock(Order order)
        {
            foreach (var orderLine in order.OrderLines)
            {
                var inventory = await dbContext.Inventories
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
                    await dbContext.InventoryMovements.AddAsync(movement);

                    var sale = new InventorySale
                    {
                        ProductId = orderLine.ProductId,
                        Quantity = orderLine.Quantity,
                        OrderReference = order.OrderNumber,
                        SaleDate = DateTime.UtcNow
                    };
                    await dbContext.InventorySales.AddAsync(sale);
                }

                if (orderLine.VariantId.HasValue && orderLine.VariantId.Value > 0)
                {
                    var variant = await dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.Id == orderLine.VariantId.Value);

                    if (variant != null)
                    {
                        variant.Quantity -= orderLine.Quantity;
                        variant.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            await dbContext.SaveChangesAsync();
            logger.LogInformation("Stock confirmed for order {OrderNumber}", order.OrderNumber);
        }

        private async Task ReleaseOrderReservations(Order order)
        {
            var reservations = await dbContext.InventoryReservations
                .Where(r => r.Reference == $"Order_{order.OrderNumber}" && !r.IsReleased)
                .ToListAsync();

            foreach (var reservation in reservations)
            {
                var inventory = await dbContext.Inventories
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
                    var variant = await dbContext.ProductVariants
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
                await dbContext.SaveChangesAsync();
                logger.LogInformation("Released {Count} reservations for order {OrderNumber}",
                    reservations.Count, order.OrderNumber);
            }
        }
    }
}