using System.Threading.Tasks;

namespace DebugOman.Application.Interfaces
{
    public interface IPaymentGateway
    {
        Task<PaymentResult> CreatePaymentAsync(CreatePaymentRequest request);
        Task<bool> VerifyPaymentAsync(string transactionId);
        Task<bool> RefundAsync(string transactionId, decimal amount);
        Task<PaymentStatusResult> GetPaymentStatusAsync(string transactionId);
    }

    public class PaymentResult
    {
        public bool Success { get; set; }
        public string TransactionId { get; set; } = string.Empty;
        public string RedirectUrl { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public Dictionary<string, object> ExtraData { get; set; }

    }

    public class CreatePaymentRequest
    {
        public int OrderId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "OMR";
        public string Gateway { get; set; } = "Thawani";
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public string? ShippingAddress { get; set; }
        public string? ShippingCity { get; set; }
        public string? ShippingState { get; set; }
        public string? ShippingZipCode { get; set; }
    }

    public class PaymentStatusResult
    {
        public bool Success { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public Dictionary<string, object> ExtraData { get; set; }
    }

    public class ThawaniSessionData
    {
        public string SessionId { get; set; } = "";
        public string? ClientReferenceId { get; set; }
        public string? InvoiceNumber { get; set; }
        public string PaymentStatus { get; set; } = "";
        public decimal TotalAmount { get; set; }
        public Dictionary<string, string>? Metadata { get; set; }
    }
}