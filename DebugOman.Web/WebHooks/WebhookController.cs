using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using DebugOman.Application.DTOs.Thawani;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Data;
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

            try
            {
                using (var reader = new StreamReader(Request.Body, leaveOpen: true))
                {
                    body = await reader.ReadToEndAsync();
                }

                _logger.LogInformation("Webhook received. Body length: {BodyLength}, Body: {Body}",
                    body?.Length ?? 0,
                    body?.Length > 500 ? body.Substring(0, 500) + "..." : body ?? "(empty)");

                if (string.IsNullOrWhiteSpace(body))
                {
                    _logger.LogWarning("Empty webhook body received - this is normal for some Thawani events like checkout.created");
                    return Ok(new { received = true, message = "Empty body accepted" });
                }

                if (Request.Headers.TryGetValue("thawani-signature", out var signature) &&
                    !string.IsNullOrEmpty(signature))
                {
                    var timestamp = Request.Headers["thawani-timestamp"].ToString();
                    var webhookSecret = _configuration["Thawani:WebhookSecret"];

                    if (!string.IsNullOrEmpty(webhookSecret) && !string.IsNullOrEmpty(timestamp))
                    {
                        if (!WebhookSignatureService.VerifySignature(body, timestamp, signature!, webhookSecret))
                        {
                            _logger.LogWarning("Invalid webhook signature - ignoring");
                        }
                    }
                }

                JsonDocument? jsonDoc = null;
                try
                {
                    jsonDoc = JsonDocument.Parse(body);
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogWarning("Failed to parse webhook body as JSON: {Message}, Body: {Body}", jsonEx.Message, body);
                    return Ok(new { received = true, message = "Invalid JSON accepted" });
                }

                using (jsonDoc)
                {
                    var root = jsonDoc.RootElement;

                    var eventType = root.TryGetProperty("event_type", out var eventTypeProp)
                        ? eventTypeProp.GetString()
                        : "unknown";

                    _logger.LogInformation("Processing webhook event: {EventType}", eventType);

                    switch (eventType?.ToLower())
                    {
                        case "checkout.completed":
                        case "checkout.completed_successful":
                        case "payment.succeeded":
                            await HandleCheckoutCompleted(root);
                            break;

                        case "payment.failed":
                            await HandlePaymentFailed(root);
                            break;

                        case "payment.pending":
                            _logger.LogInformation("Payment pending event received - no action needed");
                            break;

                        case "checkout.created":
                            _logger.LogInformation("Checkout created event received - no action needed");
                            break;

                        default:
                            _logger.LogInformation("Unhandled event type: {EventType}", eventType);
                            break;
                    }
                }

                return Ok(new { received = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Webhook processing failed. Body: {Body}", body?.Length > 500 ? body.Substring(0, 500) : body);
                return Ok(new { received = true, error = "Processed with error" });
            }
        }

        private async Task HandleCheckoutCompleted(JsonElement root)
        {
            try
            {
                string? sessionId = null;
                string? paymentId = null;

                if (root.TryGetProperty("data", out var data))
                {
                    sessionId = data.TryGetProperty("session_id", out var sid) ? sid.GetString() : null;
                    paymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;

                    var paymentStatus = data.TryGetProperty("payment_status", out var ps) ? ps.GetString() : null;
                    _logger.LogInformation("Checkout completed - SessionId: {SessionId}, PaymentId: {PaymentId}, Status: {Status}",
                        sessionId, paymentId, paymentStatus);
                }

                var transactionId = sessionId ?? paymentId;
                if (string.IsNullOrEmpty(transactionId))
                {
                    _logger.LogWarning("No session_id or payment_id found in webhook data");
                    return;
                }

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .ThenInclude(i => i.Order)
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found for transaction: {TransactionId}", transactionId);
                    return;
                }

                if (payment.Status != PaymentStatus.Paid)
                {
                    payment.Status = PaymentStatus.Paid;
                    payment.UpdatedAt = DateTime.UtcNow;

                    if (payment.Invoice != null)
                    {
                        payment.Invoice.PaymentStatus = PaymentStatus.Paid;
                        payment.Invoice.PaidAt = DateTime.UtcNow;
                        payment.Invoice.UpdatedAt = DateTime.UtcNow;

                        if (payment.Invoice.Order != null)
                        {
                            payment.Invoice.Order.PaymentStatus = PaymentStatus.Paid;
                            payment.Invoice.Order.Status = OrderStatus.Processing;
                            payment.Invoice.Order.UpdatedAt = DateTime.UtcNow;
                        }
                    }

                    await _dbContext.SaveChangesAsync();
                    _logger.LogInformation("Payment confirmed for transaction: {TransactionId}", transactionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling checkout completed");
            }
        }

        private async Task HandlePaymentFailed(JsonElement root)
        {
            try
            {
                string? sessionId = null;
                string? paymentId = null;
                string? reason = null;

                if (root.TryGetProperty("data", out var data))
                {
                    sessionId = data.TryGetProperty("session_id", out var sid) ? sid.GetString() : null;
                    paymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;
                    reason = data.TryGetProperty("reason", out var r) ? r.GetString() : null;
                }

                var transactionId = sessionId ?? paymentId;
                if (string.IsNullOrEmpty(transactionId))
                {
                    _logger.LogWarning("No session_id or payment_id found in failed payment webhook");
                    return;
                }

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .ThenInclude(i => i.Order)
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                if (payment != null && payment.Status != PaymentStatus.Failed)
                {
                    payment.Status = PaymentStatus.Failed;
                    payment.Notes = $"Payment failed - Reason: {reason}";
                    payment.UpdatedAt = DateTime.UtcNow;

                    if (payment.Invoice?.Order != null)
                    {
                        payment.Invoice.Order.PaymentStatus = PaymentStatus.Failed;
                        payment.Invoice.Order.Status = OrderStatus.Cancelled;
                        payment.Invoice.Order.UpdatedAt = DateTime.UtcNow;
                    }

                    await _dbContext.SaveChangesAsync();
                    _logger.LogWarning("Payment failed for transaction: {TransactionId}, Reason: {Reason}", transactionId, reason);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling payment failed");
            }
        }
    }
}