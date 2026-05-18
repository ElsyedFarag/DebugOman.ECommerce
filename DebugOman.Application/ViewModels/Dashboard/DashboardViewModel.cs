using DebugOman.Application.DTOs.Dashboard;
using DebugOman.Application.ViewModels.AuditLogs;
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
        public List<AuditLog> RecentActivities { get; set; } = new();
        public ActivityFeedStats ActivityStats { get; set; } = new();

        public List<SalesDataPoint> SalesData => MonthlySales?.Select(m => new SalesDataPoint
        {
            Month = m.MonthName,
            Total = m.TotalSales
        }).ToList() ?? new List<SalesDataPoint>();
    }
}
