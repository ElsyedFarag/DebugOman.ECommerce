namespace DebugOman.Application.DTOs.Dashboard
{

    // DTO Classes
    public class DashboardStatsDto
    {
        public ProductStatsDto Products { get; set; } = new();
        public OrderStatsDto Orders { get; set; } = new();
        public RevenueStatsDto Revenue { get; set; } = new();
        public CustomerStatsDto Customers { get; set; } = new();
        public InvoiceStatsDto Invoices { get; set; } = new();
        public EmployeeStatsDto Employees { get; set; } = new();
    }

    public class ProductStatsDto
    {
        public int Total { get; set; }
        public int Active { get; set; }
        public int OutOfStock { get; set; }
        public decimal ActivePercentage { get; set; }
    }

    public class OrderStatsDto
    {
        public int Total { get; set; }
        public int Pending { get; set; }
        public int Completed { get; set; }
        public int Cancelled { get; set; }
        public decimal CompletionRate { get; set; }
    }

    public class RevenueStatsDto
    {
        public decimal Total { get; set; }
        public decimal Today { get; set; }
        public decimal ThisMonth { get; set; }
        public decimal LastMonth { get; set; }
        public decimal GrowthPercentage { get; set; }
    }

    public class CustomerStatsDto
    {
        public int Total { get; set; }
        public int Active { get; set; }
        public int NewThisMonth { get; set; }
    }

    public class InvoiceStatsDto
    {
        public int Total { get; set; }
        public int Unpaid { get; set; }
        public int Overdue { get; set; }
    }

    public class EmployeeStatsDto
    {
        public int Total { get; set; }
        public int Active { get; set; }
    }

    public class MonthlySalesDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public decimal TotalSales { get; set; }
        public int OrderCount { get; set; }
        public decimal AverageOrderValue { get; set; }
    }

    public class TopProductDto
    {
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int TotalQuantitySold { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RecentOrderDto
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string? CashierName { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public string FormattedDate => OrderDate.ToString("yyyy-MM-dd HH:mm");
    }

    public class RecentCustomerDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime JoinDate { get; set; }
        public DateTime? LastLoginDate { get; set; }
    }

    public class InventoryAlertDto
    {
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public List<LowStockProductDto> LowStockProducts { get; set; } = new();
        public List<LowStockProductDto> OutOfStockProducts { get; set; } = new();
    }

    public class LowStockProductDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int MinimumThreshold { get; set; }
    }

    public class SalesDataPoint
    {
        public string Month { get; set; }
        public decimal Total { get; set; }
    }
}
