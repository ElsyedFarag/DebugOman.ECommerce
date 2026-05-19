using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DebugOman.Application.Interfaces;
using DebugOman.Infrastructure.Persistence;
using DebugOman.Domain.Enums;

namespace DebugOman.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentGateway _paymentGateway;
        private readonly ApplicationDbContext _dbContext;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(
            IPaymentGateway paymentGateway,
            ApplicationDbContext dbContext,
            ILogger<PaymentController> logger)
        {
            _paymentGateway = paymentGateway;
            _dbContext = dbContext;
            _logger = logger;
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreatePayment([FromBody] CreatePaymentRequest request)
        {
            try
            {
                _logger.LogInformation("CreatePayment request received for OrderId: {OrderId}", request?.OrderId);

                if (request == null || request.OrderId <= 0)
                    return BadRequest(new { error = "Invalid order ID" });

                var order = await _dbContext.Orders
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Product)
                    .Include(o => o.Invoices)
                    .FirstOrDefaultAsync(o => o.Id == request.OrderId);

                if (order == null)
                    return NotFound(new { error = $"Order {request.OrderId} not found" });

                if (order.PaymentStatus == PaymentStatus.Paid)
                    return BadRequest(new { error = "Order has already been paid" });

                if (order.OrderLines == null || !order.OrderLines.Any())
                    return BadRequest(new { error = "Order has no items to pay for" });

                var paymentRequest = new CreatePaymentRequest
                {
                    OrderId = order.Id,
                    Amount = order.TotalAmount,
                    Currency = request.Currency,
                    Gateway = request.Gateway,
                    CustomerName = request.CustomerName ?? order.CustomerName,
                    CustomerEmail = request.CustomerEmail ?? order.CustomerEmail,
                    CustomerPhone = request.CustomerPhone ?? order.CustomerPhone,
                    ShippingAddress = request.ShippingAddress ?? order.ShippingAddress,
                    ShippingCity = request.ShippingCity ?? order.ShippingCity,
                    ShippingState = request.ShippingState ?? order.ShippingState,
                    ShippingZipCode = request.ShippingZipCode ?? order.ShippingZipCode
                };

                var result = await _paymentGateway.CreatePaymentAsync(paymentRequest);

                if (!result.Success)
                    return BadRequest(new { error = result.ErrorMessage });

                return Ok(new
                {
                    success = true,
                    redirect_url = result.RedirectUrl,
                    transaction_id = result.TransactionId,
                    order_id = order.Id,
                    order_number = order.OrderNumber,
                    amount = order.TotalAmount,
                    extra_data = result.ExtraData
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreatePayment for OrderId: {OrderId}", request?.OrderId);
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        [HttpGet("status/{transactionId}")]
        public async Task<IActionResult> GetPaymentStatus(string transactionId)
        {
            try
            {
                var result = await _paymentGateway.GetPaymentStatusAsync(transactionId);

                if (!result.Success)
                    return BadRequest(new { error = result.ErrorMessage });

                return Ok(new
                {
                    success = true,
                    status = result.Status,
                    transaction_id = transactionId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment status");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        [HttpGet("verify/{transactionId}")]
        public async Task<IActionResult> VerifyPaymentStatus(string transactionId)
        {
            try
            {
                _logger.LogInformation("Verifying payment status for: {TransactionId}", transactionId);

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .ThenInclude(i => i.Order)
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found: {TransactionId}", transactionId);
                    return Ok(new
                    {
                        success = false,
                        status = "not_found",
                        message = "Payment session not found"
                    });
                }

                if (payment.Status == PaymentStatus.Pending)
                {
                    var isVerified = await _paymentGateway.VerifyPaymentAsync(transactionId);

                    if (isVerified)
                    {
                        payment.Status = PaymentStatus.Paid;
                        payment.UpdatedAt = DateTime.UtcNow;

                        if (payment.Invoice?.Order != null)
                        {
                            var order = payment.Invoice.Order;
                            order.PaymentStatus = PaymentStatus.Paid;
                            order.Status = OrderStatus.Processing;
                            order.UpdatedAt = DateTime.UtcNow;

                            await ClearUserCartAfterPayment(order.CustomerId ?? 0, transactionId);
                        }

                        await _dbContext.SaveChangesAsync();

                        return Ok(new
                        {
                            success = true,
                            status = "paid",
                            message = "Payment confirmed and cart cleared successfully",
                            orderId = payment.Invoice?.Order?.Id,
                            orderNumber = payment.Invoice?.Order?.OrderNumber
                        });
                    }
                }

                var status = payment.Status switch
                {
                    PaymentStatus.Paid => "paid",
                    PaymentStatus.Failed => "failed",
                    PaymentStatus.Refunded => "refunded",
                    PaymentStatus.Partial => "partial",
                    _ => "pending"
                };

                return Ok(new
                {
                    success = status == "paid",
                    status = status,
                    message = GetStatusMessage(status),
                    paymentId = payment.Id,
                    amount = payment.Amount,
                    createdAt = payment.CreatedAt,
                    orderId = payment.Invoice?.Order?.Id,
                    orderNumber = payment.Invoice?.Order?.OrderNumber
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment status");
                return StatusCode(500, new { success = false, error = "Internal server error" });
            }
        }

        private async Task ClearUserCartAfterPayment(int customerId, string transactionId)
        {
            try
            {
                var customer = await _dbContext.Customers
                    .FirstOrDefaultAsync(c => c.Id == customerId);

                if (customer == null)
                {
                    _logger.LogWarning("Customer not found for CustomerId: {CustomerId}", customerId);
                    return;
                }

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == customer.IdentityUserId && !c.IsCheckedOut);

                if (cart != null)
                {
                    var itemsCount = cart.Items.Count;

                    cart.Items.Clear();
                    cart.IsCheckedOut = true;
                    cart.UpdatedAt = DateTime.UtcNow;

                    await _dbContext.SaveChangesAsync();

                    _logger.LogInformation("Cart cleared successfully for UserId: {UserId}, CustomerId: {CustomerId}, TransactionId: {TransactionId}, ItemsRemoved: {ItemsCount}",
                        customer.IdentityUserId, customerId, transactionId, itemsCount);
                }
                else
                {
                    _logger.LogInformation("No active cart found for UserId: {UserId}, CustomerId: {CustomerId}",
                        customer.IdentityUserId, customerId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cart after payment for CustomerId: {CustomerId}, TransactionId: {TransactionId}",
                    customerId, transactionId);
            }
        }

        [HttpPost("verify-webhook/{transactionId}")]
        public async Task<IActionResult> VerifyPaymentWebhook(string transactionId)
        {
            try
            {
                var isVerified = await _paymentGateway.VerifyPaymentAsync(transactionId);

                if (isVerified)
                {
                    var payment = await _dbContext.Payments
                        .Include(p => p.Invoice)
                        .ThenInclude(i => i.Order)
                        .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                    if (payment != null && payment.Status != PaymentStatus.Paid)
                    {
                        payment.Status = PaymentStatus.Paid;
                        payment.UpdatedAt = DateTime.UtcNow;

                        if (payment.Invoice?.Order != null)
                        {
                            var order = payment.Invoice.Order;
                            order.PaymentStatus = PaymentStatus.Paid;
                            order.Status = OrderStatus.Processing;
                            order.UpdatedAt = DateTime.UtcNow;

                            await ClearUserCartAfterPayment(order.CustomerId ?? 0, transactionId);
                        }

                        await _dbContext.SaveChangesAsync();
                    }
                }

                return Ok(new
                {
                    success = isVerified,
                    transaction_id = transactionId,
                    status = isVerified ? "paid" : "unpaid"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment webhook");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        [HttpPost("refund/{transactionId}")]
        public async Task<IActionResult> RefundPayment(string transactionId, [FromQuery] decimal amount)
        {
            try
            {
                var result = await _paymentGateway.RefundAsync(transactionId, amount);

                if (!result)
                    return BadRequest(new { error = "Refund failed" });

                return Ok(new
                {
                    success = true,
                    message = "Refund processed successfully",
                    transaction_id = transactionId,
                    amount = amount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing refund");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        private string GetStatusMessage(string status)
        {
            return status switch
            {
                "paid" => "Payment completed successfully",
                "pending" => "Payment is being processed",
                "failed" => "Payment failed",
                "refunded" => "Payment has been refunded",
                "partial" => "Partial refund processed",
                _ => "Unknown payment status"
            };
        }
    }
}