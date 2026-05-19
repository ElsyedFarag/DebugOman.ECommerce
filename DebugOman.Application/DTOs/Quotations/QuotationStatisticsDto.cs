namespace DebugOman.Application.DTOs.Quotations
{
    public class QuotationStatisticsDto
    {
        public int TotalQuotations { get; set; }
        public int DraftCount { get; set; }
        public int SentCount { get; set; }
        public int AcceptedCount { get; set; }
        public int RejectedCount { get; set; }
        public int ExpiredCount { get; set; }
        public int ConvertedCount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AcceptedAmount { get; set; }
        public decimal ConvertedAmount { get; set; }
        public double ConversionRate { get; set; }
        public double AverageResponseTime { get; set; }
    }
}