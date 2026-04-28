namespace DebugOman.Application.ViewModels.Invoices
{
    public class InvoiceStatisticsViewModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal OutstandingAmount { get; set; }
        public int TotalInvoices { get; set; }
        public int PaidInvoices { get; set; }
        public int OverdueInvoices { get; set; }
        public Dictionary<string, int> StatusStats { get; set; } = new();
        public Dictionary<string, decimal> PaymentMethodStats { get; set; } = new();
        public Dictionary<string, decimal> DailyRevenue { get; set; } = new();
        public Dictionary<string, int> MonthlyRevenue { get; set; } = new();
    }
}