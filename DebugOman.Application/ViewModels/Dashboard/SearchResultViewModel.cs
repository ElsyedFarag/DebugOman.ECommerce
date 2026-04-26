namespace DebugOman.Application.ViewModels.Dashboard
{
    public class SearchResultViewModel
    {
        public string Query { get; set; }
        public List<SearchResultItem> Products { get; set; } = new();
        public List<SearchResultItem> Orders { get; set; } = new();
        public List<SearchResultItem> Invoices { get; set; } = new();
        public List<SearchResultItem> Customers { get; set; } = new();
        public List<SearchResultItem> Employees { get; set; } = new();
        public List<SearchResultItem> Quotations { get; set; } = new();
        public List<SearchResultItem> PurchaseOrders { get; set; } = new();
        public List<SearchResultItem> Suppliers { get; set; } = new();
        public List<SearchResultItem> Brands { get; set; } = new();
        public List<SearchResultItem> Categories { get; set; } = new();

        public int TotalCount => Products.Count + Orders.Count + Invoices.Count +
                                   Customers.Count + Employees.Count + Quotations.Count +
                                   PurchaseOrders.Count + Suppliers.Count + Brands.Count + Categories.Count;
    }
}
