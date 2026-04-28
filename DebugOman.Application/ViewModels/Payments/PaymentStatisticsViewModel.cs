namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentStatisticsViewModel
    {
        public decimal TotalPayments { get; set; }
        public int TotalTransactions { get; set; }
        public decimal AveragePaymentValue { get; set; }
        public int PaymentMethodsCount { get; set; }

        public Dictionary<string, decimal> PaymentsByMethod { get; set; } = new();
        public Dictionary<string, int> PaymentsByStatus { get; set; } = new();
        public Dictionary<DateTime, decimal> DailyPayments { get; set; } = new();
        public Dictionary<string, decimal> MonthlyTrend { get; set; } = new();

        public List<RecentPaymentViewModel> RecentPayments { get; set; } = new();
    }
}