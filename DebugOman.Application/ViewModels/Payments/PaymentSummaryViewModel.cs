namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentSummaryViewModel
    {
        public decimal TotalAmount { get; set; }
        public int TotalCount { get; set; }
        public int PaidCount { get; set; }
        public int PendingCount { get; set; }
        public int FailedCount { get; set; }
        public int RefundedCount { get; set; }
        public decimal PaidRate => TotalCount > 0 ? PaidCount * 100.0m / TotalCount : 0;
    }
}