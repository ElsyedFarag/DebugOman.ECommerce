namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentListViewModel
    {
        public List<PaymentViewModel> Payments { get; set; } = new();
        public PaymentFilterViewModel Filter { get; set; } = new();
        public PaymentSummaryViewModel Summary { get; set; } = new();
    }
}