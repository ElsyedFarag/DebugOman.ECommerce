using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = $"{RoleConst.Admin}", AuthenticationSchemes = "Identity.Application")] 
    public class DashboardController : Controller
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IActionResult> Index()
        {
            var stats = await _dashboardService.GetDashboardStatsAsync();
            var monthlySales = await _dashboardService.GetMonthlySalesAsync(6);
            var topProducts = await _dashboardService.GetTopProductsAsync(5);
            var recentOrders = await _dashboardService.GetRecentOrdersAsync(10);
            var recentCustomers = await _dashboardService.GetRecentCustomersAsync(5);
            var inventoryAlerts = await _dashboardService.GetInventoryAlertsAsync();
            var recentQuotations = await _dashboardService.GetRecentQuotationsAsync(5); 
            var quotationStats = await _dashboardService.GetQuotationStatsAsync();        

            var viewModel = new DashboardViewModel
            {
                Stats = stats,
                MonthlySales = monthlySales,
                TopProducts = topProducts,
                RecentOrders = recentOrders,
                RecentCustomers = recentCustomers,
                InventoryAlerts = inventoryAlerts,
                RecentQuotations = recentQuotations, 
                QuotationStats = quotationStats         
            };

            return View(viewModel);
        }
    }

}