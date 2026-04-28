namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationItemViewModel
    {
        public int Id { get; set; }

        // Product information
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductSku { get; set; }
        public string? ProductDescription { get; set; }

        // Pricing
        public int Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal DiscountPerUnit { get; set; }
        public decimal LineDiscountPercentage { get; set; }

        // Calculated
        public decimal TotalPrice => (UnitPrice - DiscountPerUnit) * Quantity;

        // Notes
        public string? Notes { get; set; }

        // For display
        public string DisplayText => string.IsNullOrEmpty(ProductName) ? $"Product ID: {ProductId}" : ProductName;
    }
}
