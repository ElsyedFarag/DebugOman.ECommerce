namespace DebugOman.Application.ViewModels.Quotations
{
    public class SalesPersonStatistic
    {
        public int SalesPersonId { get; set; }
        public string SalesPersonName { get; set; } = string.Empty;
        public int QuotationsCount { get; set; }
        public decimal TotalValue { get; set; }
        public decimal AcceptedValue { get; set; }
        public double ConversionRate { get; set; }
        public double AcceptanceRate => QuotationsCount > 0 ? (double)AcceptedValue / (double)TotalValue * 100 : 0;
    }
}
