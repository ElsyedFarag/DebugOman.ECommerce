namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentDetailsViewModel
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public decimal AbsoluteAmount => Math.Abs(Amount);
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusColor { get; set; } = string.Empty;
        public bool IsRefund => Amount < 0;

        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal InvoiceTotalAmount { get; set; }
        public decimal InvoicePaidAmount { get; set; }
        public decimal InvoiceRemainingAmount { get; set; }
        public string InvoiceStatus { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;

        public int PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string? PaymentMethodDescription { get; set; }

        public string? ReferenceNumber { get; set; }
        public string? TransactionId { get; set; }
        public string? Notes { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public int? RefundedFromPaymentId { get; set; }
        public bool CanRefund => Status == "Paid" && Amount > 0;

        public List<PaymentRefundViewModel> Refunds { get; set; } = new();
        public List<GatewayTransactionViewModel> Transactions { get; set; } = new();
    }
}