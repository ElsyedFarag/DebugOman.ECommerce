namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerReportsViewModel
    {
        // Summary Statistics
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int InactiveCustomers { get; set; }
        public int VerifiedCustomers { get; set; }
        public int UnverifiedCustomers { get; set; }
        public int NewCustomersThisMonth { get; set; }
        public int NewCustomersLastMonth { get; set; }

        // Revenue Statistics
        public decimal TotalRevenue { get; set; }
        public decimal AverageRevenuePerCustomer => TotalCustomers > 0 ? TotalRevenue / TotalCustomers : 0;
        public decimal RevenueThisMonth { get; set; }
        public decimal RevenueLastMonth { get; set; }
        public decimal RevenueGrowth => RevenueLastMonth > 0 ? (RevenueThisMonth - RevenueLastMonth) / RevenueLastMonth * 100 : 0;

        // Charts Data
        public Dictionary<string, int> MonthlyStats { get; set; } = new();
        public Dictionary<string, decimal> TopCustomers { get; set; } = new();
        public Dictionary<string, int> CustomerByCountry { get; set; } = new();

        // Lists
        public List<CustomerActivityViewModel> RecentActivities { get; set; } = new();
        public List<CustomerOrderSummaryViewModel> RecentOrders { get; set; } = new();

        // Computed properties for display
        public string FormattedTotalRevenue => TotalRevenue.ToString("C");
        public string FormattedAverageRevenue => AverageRevenuePerCustomer.ToString("C");
        public string RevenueGrowthClass => RevenueGrowth >= 0 ? "text-success" : "text-danger";
        public string RevenueGrowthIcon => RevenueGrowth >= 0 ? "▲" : "▼";
    }
}