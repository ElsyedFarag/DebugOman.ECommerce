namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationStatistics
    {
        // Counts
        public int TotalQuotations { get; set; }
        public int DraftCount { get; set; }
        public int SentCount { get; set; }
        public int ViewedCount { get; set; }
        public int NegotiatingCount { get; set; }
        public int AcceptedCount { get; set; }
        public int RejectedCount { get; set; }
        public int ExpiredCount { get; set; }
        public int ConvertedCount { get; set; }
        public int CancelledCount { get; set; }

        // Values
        public decimal TotalValue { get; set; }
        public decimal AcceptedValue { get; set; }
        public decimal ConvertedValue { get; set; }
        public decimal RejectedValue { get; set; }

        // Averages & Rates
        public decimal AverageQuotationValue { get; set; }
        public decimal MedianQuotationValue { get; set; }
        public double ConversionRate { get; set; }
        public double AcceptanceRate { get; set; }
        public double RejectionRate { get; set; }

        // Response Times
        public double AverageResponseTimeHours { get; set; }
        public double FastestResponseHours { get; set; }
        public double SlowestResponseHours { get; set; }

        // Quotation Types
        public int StandardQuotationsCount { get; set; }
        public int ManualQuotationsCount { get; set; }
        public decimal StandardQuotationsValue { get; set; }
        public decimal ManualQuotationsValue { get; set; }

        // Monthly Stats
        public Dictionary<string, int> MonthlyQuotations { get; set; } = new();
        public Dictionary<string, decimal> MonthlyValues { get; set; } = new();

        // Status Percentages
        public Dictionary<string, double> StatusPercentages { get; set; } = new();

        // Alert
        public int ExpiredActiveCount { get; set; }

        // Top Performers
        public List<CustomerStatistic> TopCustomers { get; set; } = new();
        public List<SalesPersonStatistic> TopSalesPersons { get; set; } = new();
    }
}
