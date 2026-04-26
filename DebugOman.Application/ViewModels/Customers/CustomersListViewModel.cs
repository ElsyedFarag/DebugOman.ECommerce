namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomersListViewModel
    {
        public IEnumerable<CustomerListItemViewModel> Customers { get; set; } = new List<CustomerListItemViewModel>();

        // Statistics
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int InactiveCustomers { get; set; }
        public int VerifiedCustomers { get; set; }
        public int UnverifiedCustomers { get; set; }
        public decimal TotalRevenue { get; set; }

        // Filter options (for UI)
        public string? SearchTerm { get; set; }
        public string? StatusFilter { get; set; }
        public string? VerifiedFilter { get; set; }

        // Available filter values
        public List<string> AvailableStatusFilters { get; set; } = new() { "all", "active", "inactive" };
        public List<string> AvailableVerifiedFilters { get; set; } = new() { "all", "verified", "unverified" };
    }
}