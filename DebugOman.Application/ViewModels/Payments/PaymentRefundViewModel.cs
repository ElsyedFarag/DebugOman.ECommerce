namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentRefundViewModel
    {
        public int Id { get; set; }
        public decimal RefundAmount { get; set; }
        public DateTime RefundDate { get; set; }
        public string? Reason { get; set; }
        public string? ProcessedBy { get; set; }
    }
}