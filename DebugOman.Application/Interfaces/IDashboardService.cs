using DebugOman.Application.DTOs.Dashboard;

namespace DebugOman.Application.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetDashboardStatsAsync();
        Task<List<MonthlySalesDto>> GetMonthlySalesAsync(int months = 6);
        Task<List<TopProductDto>> GetTopProductsAsync(int count = 5);
        Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 10);
        Task<List<RecentCustomerDto>> GetRecentCustomersAsync(int count = 5);
        Task<InventoryAlertDto> GetInventoryAlertsAsync();
    }
}
