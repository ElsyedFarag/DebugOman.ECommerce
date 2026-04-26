namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationStatistics
    {
        // الإحصائيات الأساسية
        public int TotalQuotations { get; set; }

        // توزيع الحالات
        public int DraftCount { get; set; }
        public int SentCount { get; set; }
        public int ViewedCount { get; set; }
        public int NegotiatingCount { get; set; }
        public int AcceptedCount { get; set; }
        public int RejectedCount { get; set; }
        public int ExpiredCount { get; set; }
        public int ConvertedCount { get; set; }
        public int CancelledCount { get; set; }

        // القيم المالية
        public decimal TotalValue { get; set; }
        public decimal AcceptedValue { get; set; }
        public decimal ConvertedValue { get; set; }
        public decimal RejectedValue { get; set; }

        // المقاييس الإحصائية
        public decimal AverageQuotationValue { get; set; }
        public decimal MedianQuotationValue { get; set; }

        // نسب التحويل
        public double ConversionRate { get; set; }      // Converted / Accepted
        public double AcceptanceRate { get; set; }      // Accepted / Sent
        public double RejectionRate { get; set; }       // Rejected / Sent

        // أوقات الاستجابة
        public double AverageResponseTimeHours { get; set; }
        public double FastestResponseHours { get; set; }
        public double SlowestResponseHours { get; set; }

        // عروض الأسعار المنتهية
        public int ExpiredActiveCount { get; set; }     // عروض منتهية لم يتم تحديث حالتها

        // إحصائيات شهرية
        public Dictionary<string, int> MonthlyQuotations { get; set; } = new();
        public Dictionary<string, decimal> MonthlyValues { get; set; } = new();

        // تحليل حسب النوع (Standard / Manual)
        public int StandardQuotationsCount { get; set; }
        public int ManualQuotationsCount { get; set; }
        public decimal StandardQuotationsValue { get; set; }
        public decimal ManualQuotationsValue { get; set; }

        // أفضل العملاء
        public List<CustomerStatistic> TopCustomers { get; set; } = new();

        // أفضل مندوبي المبيعات
        public List<SalesPersonStatistic> TopSalesPersons { get; set; } = new();

        // النسب المئوية للحالات
        public Dictionary<string, double> StatusPercentages { get; set; } = new();
    }
}
