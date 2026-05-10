using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DebugOman.Application.Interfaces;
using DebugOman.Application.DTOs.Thawani;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Data;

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

        private string GetBaseUrl()
        {
            return _settings.BaseUrl;
        }

        public async Task<PaymentResult> CreatePaymentAsync(CreatePaymentRequest request)
        {
            if (request == null)
                return new PaymentResult { Success = false, ErrorMessage = "Request is null" };

            if (request.OrderId <= 0)
                return new PaymentResult { Success = false, ErrorMessage = "Invalid Order ID" };

            if (request.Amount <= 0)
                return new PaymentResult { Success = false, ErrorMessage = "Invalid payment amount" };

            try
            {
                _logger.LogInformation("Starting payment creation for order: {OrderId}, Amount: {Amount} OMR", request.OrderId, request.Amount);

                var order = await _dbContext.Orders
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Product)
                    .Include(o => o.Invoices)
                    .FirstOrDefaultAsync(o => o.Id == request.OrderId);

                if (order == null)
                {
                    _logger.LogWarning("Order not found: {OrderId}", request.OrderId);
                    return new PaymentResult { Success = false, ErrorMessage = "Order not found" };
                }

                if (order.OrderLines == null || !order.OrderLines.Any())
                {
                    _logger.LogWarning("Order has no products: {OrderId}", order.Id);
                    return new PaymentResult { Success = false, ErrorMessage = "Order has no products to pay for" };
                }

                var products = new List<object>();
                decimal totalAmountInBaisa = 0;

                foreach (var ol in order.OrderLines)
                {
                    var unitPrice = ol.UnitPrice;
                    var productName = ol.ProductNameSnapshot ?? ol.Product?.Name ?? $"Product-{ol.ProductId}";

                    var unitAmountInBaisa = (int)(unitPrice * 1000);

                    if (unitAmountInBaisa < 100) unitAmountInBaisa = 100;
                    if (productName.Length > 40) productName = productName.Substring(0, 37) + "...";

                    var productTotalInBaisa = unitAmountInBaisa * ol.Quantity;
                    totalAmountInBaisa += productTotalInBaisa;

                    products.Add(new
                    {
                        name = productName,
                        unit_amount = unitAmountInBaisa,
                        quantity = ol.Quantity
                    });
                }

                const int minimumTotalAmountInBaisa = 100;
                if (totalAmountInBaisa < minimumTotalAmountInBaisa)
                {
                    var errorMsg = $"Total amount {totalAmountInBaisa}Baisa is less than minimum {minimumTotalAmountInBaisa}Baisa";
                    _logger.LogError(errorMsg);
                    return new PaymentResult { Success = false, ErrorMessage = errorMsg };
                }

                var clientReferenceId = $"ORD{order.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                if (clientReferenceId.Length > 50)
                    clientReferenceId = clientReferenceId.Substring(0, 50);

                var metadata = new Dictionary<string, string>
                {
                    { "order_id", order.Id.ToString() },
                    { "customer_name", (request.CustomerName ?? order.CustomerName ?? "Guest") },
                    { "customer_email", request.CustomerEmail ?? order.CustomerEmail ?? "guest@example.com" }
                };


                var body = new
                {
                    client_reference_id = clientReferenceId,
                    mode = "payment",
                    products = products,
                    success_url = _settings.SuccessUrl,
                    cancel_url = _settings.CancelUrl,  
                    expire_in_minutes = _settings.ExpireInMinutes,
                    metadata = metadata
                };

                var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });

                _logger.LogInformation("Request Body: {Json}", json);
                _logger.LogInformation("Secret Key (first 10 chars): {Key}", _settings.SecretKey?.Substring(0, Math.Min(10, _settings.SecretKey?.Length ?? 0)));

                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{GetBaseUrl()}checkout/session");
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);
                requestMessage.Content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Response Body: {Response}", responseJson);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Thawani API returned error status: {StatusCode}, Response: {Response}", response.StatusCode, responseJson);
                    await CreateFailedPaymentRecord(order, order.TotalAmount, $"HTTP {response.StatusCode}: {responseJson}");
                    return new PaymentResult { Success = false, ErrorMessage = $"Payment gateway error: {response.StatusCode}" };
                }

                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;

                var success = root.TryGetProperty("success", out var s) && s.GetBoolean();
                var description = root.TryGetProperty("description", out var d) ? d.GetString() : "Unknown error";

                if (!success)
                {
                    _logger.LogError("Thawani returned error: {Description}", description);
                    await CreateFailedPaymentRecord(order, order.TotalAmount, description);
                    return new PaymentResult { Success = false, ErrorMessage = description };
                }

                var data = root.GetProperty("data");
                var sessionId = data.GetProperty("session_id").GetString();
                var invoice = data.TryGetProperty("invoice", out var inv) ? inv.GetString() : null;

                if (string.IsNullOrEmpty(sessionId))
                {
                    await CreateFailedPaymentRecord(order, order.TotalAmount, "No session ID returned");
                    return new PaymentResult { Success = false, ErrorMessage = "No session ID returned" };
                }


                var checkoutData = new ThawaniCheckoutData
                {
                    SessionId = sessionId,
                    Invoice = invoice ?? string.Empty,
                    PaymentStatus = data.TryGetProperty("payment_status", out var ps) ? ps.GetString() : "unpaid",
                    CreatedAt = data.TryGetProperty("created_at", out var ct) ? DateTime.Parse(ct.GetString()!) : DateTime.UtcNow
                };

                var payment = await CreatePaymentRecord(order, checkoutData, order.TotalAmount);
                if (payment != null)
                    await CreatePaymentTransaction(payment, sessionId, responseJson, "Create");


                var redirectUrl = $"{_settings.CheckoutUrl}/{sessionId}?key={_settings.PublishableKey}";
                _logger.LogInformation("✅ Payment session created! SessionId: {SessionId}", sessionId);

                return new PaymentResult
                {
                    Success = true,
                    TransactionId = sessionId,
                    RedirectUrl = redirectUrl,
                    ExtraData = new Dictionary<string, object>
                    {
                        { "session_id", sessionId },
                        { "order_id", order.Id },
                        { "order_number", order.OrderNumber }
                    }
                };
            }
            catch (JsonException jsonEx)
            {
                _logger.LogError(jsonEx, "JSON parsing error");
                return new PaymentResult { Success = false, ErrorMessage = $"JSON Error: {jsonEx.Message}" };
            }
            catch (HttpRequestException httpEx)
            {
                _logger.LogError(httpEx, "HTTP error in CreatePaymentAsync");
                return new PaymentResult { Success = false, ErrorMessage = $"Network error: {httpEx.Message}" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error in CreatePaymentAsync");
                return new PaymentResult { Success = false, ErrorMessage = ex.Message };
            }
        }
        public async Task<bool> VerifyPaymentAsync(string transactionId)
        {
            try
            {
                _logger.LogInformation("Verifying payment: {TransactionId}", transactionId);

                using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"{GetBaseUrl()}checkout/session/{transactionId}");
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Verify Response: {StatusCode} - {Body}", response.StatusCode, responseJson);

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

                var payment = await _dbContext.Payments
                    .Include(p => p.Invoice)
                    .ThenInclude(i => i.Order)
                    .FirstOrDefaultAsync(p => p.TransactionId == transactionId);

                if (payment != null && payment.Status != (isPaid ? PaymentStatus.Paid : PaymentStatus.Failed))
                {
                    payment.Status = isPaid ? PaymentStatus.Paid : PaymentStatus.Failed;
                    payment.UpdatedAt = DateTime.UtcNow;

                    if (payment.Invoice?.Order != null)
                    {
                        payment.Invoice.Order.PaymentStatus = isPaid ? PaymentStatus.Paid : PaymentStatus.Failed;
                        payment.Invoice.Order.UpdatedAt = DateTime.UtcNow;

                        if (isPaid && payment.Invoice.Order.Status == OrderStatus.Pending)
                            payment.Invoice.Order.Status = OrderStatus.Processing;
                    }

                    await _dbContext.SaveChangesAsync();
                    _logger.LogInformation("Payment status updated to {Status}", isPaid ? "Paid" : "Failed");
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

                var refundRequest = new { payment_id = transactionId, reason = "Customer refund", amount = (int)(amount * 1000) };
                var json = JsonSerializer.Serialize(refundRequest);

                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{GetBaseUrl()}refunds");
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);
                requestMessage.Content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Refund Response: {StatusCode} - {Body}", response.StatusCode, responseJson);

                if (!response.IsSuccessStatusCode)
                {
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
                    Notes = $"Refund for transaction {transactionId}. Amount: {amount}",
                    RefundedFromPaymentId = payment.Id,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = "System"
                };

                await _dbContext.Payments.AddAsync(refundPayment);
                payment.Status = amount >= payment.Amount ? PaymentStatus.Refunded : PaymentStatus.Partial;
                payment.UpdatedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("Refund completed successfully");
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
                _logger.LogInformation("Getting payment status: {TransactionId}", transactionId);

                using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"{GetBaseUrl()}checkout/session/{transactionId}");
                requestMessage.Headers.Add("thawani-api-key", _settings.SecretKey);

                var response = await _httpClient.SendAsync(requestMessage);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new PaymentStatusResult { Success = false, ErrorMessage = $"HTTP Error: {response.StatusCode}" };
                }

                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;
                var success = root.TryGetProperty("success", out var s) && s.GetBoolean();

                if (!success)
                {
                    var description = root.TryGetProperty("description", out var d) ? d.GetString() : "Unknown error";
                    return new PaymentStatusResult { Success = false, ErrorMessage = description };
                }

                var data = root.GetProperty("data");
                var paymentStatus = data.GetProperty("payment_status").GetString();

                return new PaymentStatusResult { Success = true, Status = paymentStatus ?? "unknown" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment status");
                return new PaymentStatusResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        private async Task<Payment> CreatePaymentRecord(Order order, ThawaniCheckoutData checkoutData, decimal amount)
        {
            var paymentMethod = await _dbContext.PaymentMethods.FirstOrDefaultAsync(pm => pm.Name.Contains("Thawani"));

            if (paymentMethod == null)
            {
                paymentMethod = new PaymentMethod
                {
                    Name = "Thawani",
                    Description = "Secure payment via Thawani - Credit/Debit Cards",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    DisplayOrder = 5,
                    Gateway = "Thawani",
                };
                await _dbContext.PaymentMethods.AddAsync(paymentMethod);
                await _dbContext.SaveChangesAsync();
                _logger.LogInformation("Thawani payment method was automatically added to database");
            }

            var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.OrderId == order.Id)
                ?? throw new InvalidOperationException($"No invoice for order {order.Id}");

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                PaymentMethodId = paymentMethod.Id,
                Amount = amount,
                Status = PaymentStatus.Pending,
                ReferenceNumber = checkoutData.Invoice,
                TransactionId = checkoutData.SessionId,
                Notes = $"Thawani session created at {checkoutData.CreatedAt}",
                CreatedBy = "System",
                CreatedAt = DateTime.UtcNow
            };
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();
            return payment;
        }

        private async Task CreateFailedPaymentRecord(Order order, decimal amount, string errorMessage)
        {
            var paymentMethod = await _dbContext.PaymentMethods.FirstOrDefaultAsync(pm => pm.Name.Contains("Thawani"));
            if (paymentMethod == null) return;
            var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.OrderId == order.Id);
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
                CreatedAt = DateTime.UtcNow
            };
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();
        }

        private async Task CreatePaymentTransaction(Payment payment, string gatewayTransactionId, string response, string transactionType)
        {
            var transaction = new PaymentTransaction
            {
                PaymentId = payment.Id,
                TransactionType = transactionType,
                GatewayTransactionId = gatewayTransactionId,
                GatewayResponse = response?.Length > 500 ? response[..500] : response,
                Amount = payment.Amount,
                Status = payment.Status.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _dbContext.PaymentTransactions.AddAsync(transaction);
            await _dbContext.SaveChangesAsync();
        }
    }
}