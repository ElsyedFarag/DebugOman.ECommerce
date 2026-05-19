namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerOrderLineViewModel
    {
        public int? ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? Sku { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }

        // Computed properties
        public string FormattedUnitPrice => UnitPrice.ToString("C");
        public string FormattedTotalPrice => TotalPrice.ToString("C");
        public string? ProductImageUrl { get; set; }
    }
}