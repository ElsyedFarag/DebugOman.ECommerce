namespace DebugOman.Application.ViewModels.Quotations
{
    public class CustomerStatistic
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int QuotationsCount { get; set; }
        public decimal TotalValue { get; set; }
        public decimal ConvertedValue { get; set; }
        public double ConversionRate => TotalValue > 0 ? (double)(ConvertedValue / TotalValue) * 100 : 0;
    }
}
