using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.APIs
{

    [Route("api/admin/[controller]")]
    [ApiController]
    public class DashboardApiController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardApiController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _dashboardService.GetDashboardStatsAsync();
            return Ok(new
            {
                products = new
                {
                    total = stats.Products.Total,
                    active = stats.Products.Active,
                    outOfStock = stats.Products.OutOfStock,
                    activePercentage = stats.Products.ActivePercentage
                },
                orders = new
                {
                    total = stats.Orders.Total,
                    pending = stats.Orders.Pending,
                    completed = stats.Orders.Completed,
                    cancelled = stats.Orders.Cancelled,
                    completionRate = stats.Orders.CompletionRate
                },
                revenue = new
                {
                    total = stats.Revenue.Total,
                    today = stats.Revenue.Today,
                    thisMonth = stats.Revenue.ThisMonth,
                    lastMonth = stats.Revenue.LastMonth,
                    growthPercentage = stats.Revenue.GrowthPercentage
                },
                customers = new
                {
                    total = stats.Customers.Total,
                    active = stats.Customers.Active,
                    newThisMonth = stats.Customers.NewThisMonth
                },
                invoices = new
                {
                    total = stats.Invoices.Total,
                    unpaid = stats.Invoices.Unpaid,
                    overdue = stats.Invoices.Overdue
                },
                employees = new
                {
                    total = stats.Employees.Total,
                    active = stats.Employees.Active
                }
            });
        }

        [HttpGet("monthly-sales")]
        public async Task<IActionResult> GetMonthlySales(int months = 6)
        {
            var sales = await _dashboardService.GetMonthlySalesAsync(months);
            return Ok(sales);
        }

        [HttpGet("top-products")]
        public async Task<IActionResult> GetTopProducts(int count = 5)
        {
            var products = await _dashboardService.GetTopProductsAsync(count);
            return Ok(products);
        }

        [HttpGet("recent-orders")]
        public async Task<IActionResult> GetRecentOrders(int count = 10)
        {
            var orders = await _dashboardService.GetRecentOrdersAsync(count);
            return Ok(orders);
        }

        [HttpGet("recent-customers")]
        public async Task<IActionResult> GetRecentCustomers(int count = 5)
        {
            var customers = await _dashboardService.GetRecentCustomersAsync(count);
            return Ok(customers);
        }

        [HttpGet("inventory-alerts")]
        public async Task<IActionResult> GetInventoryAlerts()
        {
            var alerts = await _dashboardService.GetInventoryAlertsAsync();
            return Ok(alerts);
        }

       

     
        [HttpGet("all-data")]
        public async Task<IActionResult> GetAllDashboardData()
        {
            var stats = await _dashboardService.GetDashboardStatsAsync();
            var monthlySales = await _dashboardService.GetMonthlySalesAsync(6);
            var topProducts = await _dashboardService.GetTopProductsAsync(5);
            var recentOrders = await _dashboardService.GetRecentOrdersAsync(10);
            var recentCustomers = await _dashboardService.GetRecentCustomersAsync(5);
            var inventoryAlerts = await _dashboardService.GetInventoryAlertsAsync();

           
            return Ok(new
            {
                stats = new
                {
                    products = new { stats.Products.Total, stats.Products.Active, stats.Products.OutOfStock, stats.Products.ActivePercentage },
                    orders = new { stats.Orders.Total, stats.Orders.Pending, stats.Orders.Completed, stats.Orders.Cancelled, stats.Orders.CompletionRate },
                    revenue = new { stats.Revenue.Total, stats.Revenue.Today, stats.Revenue.ThisMonth, stats.Revenue.LastMonth, stats.Revenue.GrowthPercentage },
                    customers = new { stats.Customers.Total, stats.Customers.Active, stats.Customers.NewThisMonth },
                    invoices = new { stats.Invoices.Total, stats.Invoices.Unpaid, stats.Invoices.Overdue },
                    employees = new { stats.Employees.Total, stats.Employees.Active }
                },
                monthlySales,
                topProducts,
                recentOrders,
                recentCustomers,
                inventoryAlerts,
            });
        }

    }
}
