namespace DebugOman.Application.ViewModels.Products
{
    public class ProductVariantViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string? VariantName { get; set; }
        public Dictionary<string, string>? Attributes { get; set; }
        public string? AttributesJson { get; set; }
        public decimal PriceAdjustment { get; set; }
        public decimal FinalPrice { get; set; }
        public int Quantity { get; set; }
        public string? ImageUrl { get; set; }
    }
}