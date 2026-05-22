using DebugOman.Application.DTOs.Dashboard;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.ViewModels.Dashboard
{
    public class DashboardViewModel
    {
        public DashboardStatsDto Stats { get; set; } = new();
        public List<MonthlySalesDto> MonthlySales { get; set; } = new();
        public List<TopProductDto> TopProducts { get; set; } = new();
        public List<RecentOrderDto> RecentOrders { get; set; } = new();
        public List<RecentCustomerDto> RecentCustomers { get; set; } = new();
        public InventoryAlertDto InventoryAlerts { get; set; } = new();
        public List<RecentQuotationDto> RecentQuotations { get; set; } = new(); // ✅ جديد
        public QuotationStatsDto QuotationStats { get; set; } = new();          // ✅ جديد


        public List<SalesDataPoint> SalesData => MonthlySales?.Select(m => new SalesDataPoint
        {
            Month = m.MonthName,
            Total = m.TotalSales
        }).ToList() ?? new List<SalesDataPoint>();
    }
    public class RecentQuotationDto
    {
        public int Id { get; set; }
        public string QuotationNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime QuotationDate { get; set; }
        public DateTime ValidUntil { get; set; }
        public int DaysLeft { get; set; }
        public bool IsExpiringSoon => DaysLeft is > 0 and <= 7;
        public bool IsExpired => DaysLeft <= 0;
    }

    public class QuotationStatsDto
    {
        public int Total { get; set; }
        public int Draft { get; set; }
        public int Sent { get; set; }
        public int Accepted { get; set; }
        public int Rejected { get; set; }
        public int ExpiringSoon { get; set; }
        public decimal TotalValue { get; set; }
        public decimal ConversionRate { get; set; }
    }
}
