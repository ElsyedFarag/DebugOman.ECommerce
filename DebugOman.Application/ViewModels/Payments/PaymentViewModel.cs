namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentViewModel
    {
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public int PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string StatusColor { get; set; } = string.Empty;
        public string? ReferenceNumber { get; set; }
        public string? TransactionId { get; set; }
        public string? Notes { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? RefundedFromPaymentId { get; set; }
        public bool IsRefund => Amount < 0;
        public decimal AbsoluteAmount => Math.Abs(Amount);
    }
}