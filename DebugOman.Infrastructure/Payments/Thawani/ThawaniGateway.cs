using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DebugOman.Application.Interfaces;
using DebugOman.Application.DTOs.Thawani;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Persistence;

namespace DebugOman.Infrastructure.Payments.Thawani
{
    public class ThawaniGateway : IPaymentGateway
    {
        private readonly ThawaniSettings _settings;
        private readonly ApplicationDbContext _dbContext;
        private readonly ILogger<ThawaniGateway> _logger;
        private readonly HttpClient _httpClient;

        public ThawaniGateway(
            IOptions<ThawaniSettings> settings,
            ApplicationDbContext dbContext,
            ILogger<ThawaniGateway> logger)
        {
            _settings = settings.Value;
            _dbContext = dbContext;
            _logger = logger;
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        public async Task<PaymentResult> CreatePaymentAsync(CreatePaymentRequest request)
        {
            // Validate request
            if (request == null || request.OrderId <= 0 || request.Amount <= 0)
                return new PaymentResult { Success = false, ErrorMessage = "Invalid payment request" };

            try
            {
                _logger.LogInformation("Starting payment creation for order: {OrderId}, Amount: {Amount} OMR",
                    request.OrderId, request.Amount);

                // Get order with all related data
                var order = await _dbContext.Orders
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Product)
                    .Include(o => o.Invoices)
                    .FirstOrDefaultAsync(o => o.Id == request.OrderId);

                if (order == null)
                    return new PaymentResult { Success = false, ErrorMessage = "Order not found" };

                if (!order.OrderLines?.Any() == true)
                    return new PaymentResult { Success = false, ErrorMessage = "Order has no products" };

                // Check if payment already exists for this order
                var existingPayment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .FirstOrDefaultAsync(p => p.Invoice.OrderId == order.Id && p.Status == PaymentStatus.Paid);

                if (existingPayment != null)
                    return new PaymentResult { Success = false, ErrorMessage = "Order already paid" };

                // Prepare products for Thawani
                var products = new List<object>();
                decimal totalAmountInBaisa = 0;

                foreach (var ol in order.OrderLines)
                {
                    var unitAmountInBaisa = (int)(ol.UnitPrice * 1000);
                    if (unitAmountInBaisa < 100) unitAmountInBaisa = 100;

                    var productTotalInBaisa = unitAmountInBaisa * ol.Quantity;
                    totalAmountInBaisa += productTotalInBaisa;

                    var productName = ol.ProductNameSnapshot?.Length > 40
                        ? ol.ProductNameSnapshot[..37] + "..."
                        : ol.ProductNameSnapshot ?? $"Product-{ol.ProductId}";

                    products.Add(new
                    {
                        name = productName,
                        unit_amount = unitAmountInBaisa,
                        quantity = ol.Quantity
                    });
                }

                // Prepare request to Thawani
                var clientReferenceId = $"ORD{order.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                if (clientReferenceId.Length > 50)
                    clientReferenceId = clientReferenceId[..50];

                var metadata = new Dictionary<string, string>
                {
                    { "order_id", order.Id.ToString() },
                    { "order_number", order.OrderNumber },
                    { "customer_name", request.CustomerName ?? order.CustomerName ?? "Guest" },
                    { "customer_email", request.CustomerEmail ?? order.CustomerEmail ?? "guest@example.com" },
                    { "customer_phone", request.CustomerPhone ?? order.CustomerPhone ?? "" },
                    { "created_at", DateTime.UtcNow.ToString("o") }
                };

                var body = new
                {
                    client_reference_id = clientReferenceId,
                    mode = "payment",
                    products = products,
                    success_url = $"{_settings.SuccessUrl}?orderN={order.OrderNumber}",
                    cancel_url = _settings.CancelUrl,
                    expire_in_minutes = _settings.ExpireInMinutes,
                    metadata = metadata
                };

                // Send request to Thawani
                var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });

                var endpoint = $"{_settings.BaseUrl}checkout/session";
                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint);
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);
                requestMessage.Content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    await CreateFailedPaymentRecord(order, order.TotalAmount, $"HTTP {response.StatusCode}: {responseJson}");
                    return new PaymentResult { Success = false, ErrorMessage = $"Payment gateway error: {response.StatusCode}" };
                }

                // Parse response
                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;
                var success = root.TryGetProperty("success", out var s) && s.GetBoolean();

                if (!success)
                {
                    var description = root.TryGetProperty("description", out var d) ? d.GetString() : "Unknown error";
                    await CreateFailedPaymentRecord(order, order.TotalAmount, description);
                    return new PaymentResult { Success = false, ErrorMessage = description };
                }

                var data = root.GetProperty("data");
                var sessionId = data.GetProperty("session_id").GetString();
                var invoice = data.TryGetProperty("invoice", out var inv) ? inv.GetString() : null;
                var paymentStatus = data.TryGetProperty("payment_status", out var ps) ? ps.GetString() : "unpaid";

                // Create payment record in your database
                var payment = await CreateOrUpdatePaymentRecord(order, new ThawaniCheckoutData
                {
                    SessionId = sessionId!,
                    Invoice = invoice ?? string.Empty,
                    PaymentStatus = paymentStatus,
                    CreatedAt = DateTime.UtcNow
                }, order.TotalAmount);

                // Create transaction record
                await CreatePaymentTransaction(payment, sessionId!, responseJson, "Create", PaymentStatus.Pending);

                // Update order with Thawani reference
                order.UpdatedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();

                // Build redirect URL
                var redirectUrl = $"{_settings.CheckoutUrl}/{sessionId}?key={_settings.PublishableKey}";
                _logger.LogInformation("✅ Payment session created! SessionId: {SessionId}, PaymentId: {PaymentId}",
                    sessionId, payment.Id);

                return new PaymentResult
                {
                    Success = true,
                    TransactionId = sessionId,
                    RedirectUrl = redirectUrl,
                    ExtraData = new Dictionary<string, object>
                    {
                        { "session_id", sessionId },
                        { "payment_id", payment.Id },
                        { "order_id", order.Id },
                        { "order_number", order.OrderNumber },
                        { "invoice_number", payment.ReferenceNumber }
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error in CreatePaymentAsync");
                return new PaymentResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        private async Task<Payment> CreateOrUpdatePaymentRecord(Order order, ThawaniCheckoutData checkoutData, decimal amount)
        {
            var paymentMethod = await _dbContext.PaymentMethods
                .FirstOrDefaultAsync(pm => pm.Gateway == "Thawani" && pm.Name.Contains("Thawani"));

            if (paymentMethod == null)
            {
                paymentMethod = new PaymentMethod
                {
                    Name = "Thawani - Credit/Debit Cards",
                    Description = "Secure payment via Thawani payment gateway",
                    IsActive = true,
                    Gateway = "Thawani",
                    DisplayOrder = 10,
                    CreatedAt = DateTime.UtcNow
                };
                await _dbContext.PaymentMethods.AddAsync(paymentMethod);
                await _dbContext.SaveChangesAsync();
            }

            var invoice = await _dbContext.Invoices
                .FirstOrDefaultAsync(i => i.OrderId == order.Id);

            if (invoice == null)
                throw new InvalidOperationException($"No invoice found for order {order.Id}");

            var existingPayment = await _dbContext.Payments
                .FirstOrDefaultAsync(p => p.TransactionId == checkoutData.SessionId);

            if (existingPayment != null)
            {
                existingPayment.ReferenceNumber = checkoutData.Invoice;
                existingPayment.UpdatedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();
                return existingPayment;
            }

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                PaymentMethodId = paymentMethod.Id,
                Amount = amount,
                Status = checkoutData.PaymentStatus == "paid" ? PaymentStatus.Paid : PaymentStatus.Pending,
                ReferenceNumber = checkoutData.Invoice,
                TransactionId = checkoutData.SessionId, 
                GatewayPaymentId = null, 
                Notes = $"Thawani payment session created at {checkoutData.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC",
                CreatedBy = "System",
                CreatedAt = DateTime.UtcNow,
                PaymentDate = DateTime.UtcNow
            };

            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            return payment;
        }
        private async Task CreatePaymentTransaction(Payment payment, string gatewayTransactionId, string response, string transactionType, PaymentStatus status)
        {
            var transaction = new PaymentTransaction
            {
                PaymentId = payment.Id,
                TransactionType = transactionType,
                GatewayTransactionId = gatewayTransactionId,
                GatewayResponse = response?.Length > 500 ? response[..500] : response,
                Amount = payment.Amount,
                Status = status.ToString(),
                CreatedAt = DateTime.UtcNow,
                IpAddress = null, // Can be set from request context
                UserAgent = null   // Can be set from request context
            };
            await _dbContext.PaymentTransactions.AddAsync(transaction);
            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Created payment transaction for PaymentId: {PaymentId}, Type: {Type}",
                payment.Id, transactionType);
        }

        private async Task CreateFailedPaymentRecord(Order order, decimal amount, string errorMessage)
        {
            var paymentMethod = await _dbContext.PaymentMethods
                .FirstOrDefaultAsync(pm => pm.Gateway == "Thawani");

            if (paymentMethod == null) return;

            var invoice = await _dbContext.Invoices
                .FirstOrDefaultAsync(i => i.OrderId == order.Id);

            if (invoice == null) return;

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                PaymentMethodId = paymentMethod.Id,
                Amount = amount,
                Status = PaymentStatus.Failed,
                ReferenceNumber = $"FAILED-{order.OrderNumber}",
                Notes = $"Thawani payment failed: {errorMessage}",
                CreatedBy = "System",
                CreatedAt = DateTime.UtcNow,
                PaymentDate = DateTime.UtcNow
            };

            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<bool> VerifyPaymentAsync(string transactionId)
        {
            try
            {
                _logger.LogInformation("Verifying payment: {TransactionId}", transactionId);

                var endpoint = $"{_settings.BaseUrl}checkout/session/{transactionId}";
                using var requestMessage = new HttpRequestMessage(HttpMethod.Get, endpoint);
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return false;

                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;
                var success = root.TryGetProperty("success", out var s) && s.GetBoolean();

                if (!success)
                    return false;

                var data = root.GetProperty("data");
                var paymentStatus = data.GetProperty("payment_status").GetString();
                var isPaid = paymentStatus?.ToLower() == "paid";

                var gatewayPaymentId = data.TryGetProperty("payment_id", out var pid) ? pid.GetString() : null;

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .ThenInclude(i => i!.Order)
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId || p.GatewayPaymentId == transactionId);

                if (payment != null && payment.Status != (isPaid ? PaymentStatus.Paid : PaymentStatus.Failed))
                {
                    var previousStatus = payment.Status;
                    payment.Status = isPaid ? PaymentStatus.Paid : PaymentStatus.Failed;
                    payment.UpdatedAt = DateTime.UtcNow;

                    if (!string.IsNullOrEmpty(gatewayPaymentId) && string.IsNullOrEmpty(payment.GatewayPaymentId))
                    {
                        payment.GatewayPaymentId = gatewayPaymentId;
                    }

                    if (isPaid)
                        payment.PaymentDate = DateTime.UtcNow;

                    await CreatePaymentTransaction(payment, transactionId, responseJson, "Verify", payment.Status);

                    if (payment.Invoice?.Order != null)
                    {
                        var order = payment.Invoice.Order;
                        order.PaymentStatus = isPaid ? PaymentStatus.Paid : PaymentStatus.Failed;
                        order.UpdatedAt = DateTime.UtcNow;

                        if (isPaid && order.Status == OrderStatus.Pending)
                            order.Status = OrderStatus.Processing;
                        else if (!isPaid)
                            order.Status = OrderStatus.Cancelled;

                        if (isPaid)
                        {
                            payment.Invoice.PaidAmount += payment.Amount;
                            payment.Invoice.PaymentStatus = payment.Invoice.PaidAmount >= payment.Invoice.TotalAmount
                                ? PaymentStatus.Paid
                                : PaymentStatus.Partial;
                            payment.Invoice.PaidAt = DateTime.UtcNow;
                            payment.Invoice.UpdatedAt = DateTime.UtcNow;
                        }
                    }

                    await _dbContext.SaveChangesAsync();
                    _logger.LogInformation("Payment status updated from {PreviousStatus} to {NewStatus}", previousStatus, payment.Status);
                }

                return isPaid;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment");
                return false;
            }
        }
        public async Task<bool> RefundAsync(string transactionId, decimal amount)
        {
            try
            {
                _logger.LogInformation("Processing refund: {TransactionId}, Amount: {Amount}", transactionId, amount);

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .ThenInclude(i => i!.Order)
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                if (payment == null)
                {
                    _logger.LogWarning("Payment not found: {TransactionId}", transactionId);
                    return false;
                }

                if (payment.Status != PaymentStatus.Paid)
                {
                    _logger.LogWarning("Cannot refund payment with status: {Status}", payment.Status);
                    return false;
                }

                if (amount > payment.Amount)
                {
                    _logger.LogWarning("Refund amount {Amount} exceeds payment amount {PaymentAmount}", amount, payment.Amount);
                    return false;
                }

                var refundRequest = new
                {
                    payment_id = transactionId,
                    reason = "Customer refund",
                    amount = (int)(amount * 1000)
                };

                var json = JsonSerializer.Serialize(refundRequest);
                var endpoint = $"{_settings.BaseUrl}refunds";

                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint);
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);
                requestMessage.Content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Refund API call failed: {Response}", responseJson);
                    return false;
                }

                var refundPayment = new Payment
                {
                    InvoiceId = payment.InvoiceId,
                    PaymentMethodId = payment.PaymentMethodId,
                    Amount = amount,
                    Status = PaymentStatus.Refunded,
                    ReferenceNumber = $"REF-{DateTime.UtcNow:yyyyMMddHHmmss}",
                    TransactionId = $"{transactionId}_REFUND_{DateTime.UtcNow.Ticks}",
                    Notes = $"Refund for transaction {transactionId}. Amount: {amount} OMR. Reason: Customer request",
                    RefundedFromPaymentId = payment.Id,
                    CreatedBy = "System",
                    CreatedAt = DateTime.UtcNow,
                    PaymentDate = DateTime.UtcNow
                };

                await _dbContext.Payments.AddAsync(refundPayment);
                await _dbContext.SaveChangesAsync();

                await CreatePaymentTransaction(refundPayment, refundPayment.TransactionId, responseJson, "Refund", PaymentStatus.Refunded);

                payment.Status = amount >= payment.Amount ? PaymentStatus.Refunded : PaymentStatus.Partial;
                payment.UpdatedAt = DateTime.UtcNow;

                if (payment.Invoice != null)
                {
                    payment.Invoice.PaidAmount -= amount;
                    payment.Invoice.PaymentStatus = payment.Invoice.PaidAmount <= 0
                        ? PaymentStatus.Pending
                        : (payment.Invoice.PaidAmount >= payment.Invoice.TotalAmount ? PaymentStatus.Paid : PaymentStatus.Partial);
                    payment.Invoice.UpdatedAt = DateTime.UtcNow;
                }

                await _dbContext.SaveChangesAsync();
                _logger.LogInformation("Refund completed successfully for transaction: {TransactionId}", transactionId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing refund");
                return false;
            }
        }

        public async Task<PaymentStatusResult> GetPaymentStatusAsync(string transactionId)
        {
            try
            {
                var payment = await _dbContext.Payments
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                if (payment == null)
                    return new PaymentStatusResult { Success = false, ErrorMessage = "Payment not found" };

                return new PaymentStatusResult
                {
                    Success = true,
                    Status = payment.Status.ToString().ToLower(),
                    ExtraData = new Dictionary<string, object>
                    {
                        { "amount", payment.Amount },
                        { "created_at", payment.CreatedAt },
                        { "reference_number", payment.ReferenceNumber! }
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment status");
                return new PaymentStatusResult { Success = false, ErrorMessage = ex.Message };
            }
        }
    }
}