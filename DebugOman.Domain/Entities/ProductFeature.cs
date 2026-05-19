namespace DebugOman.Domain.Entities
{
    public class ProductFeature
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty; // Free Shipping

        public string? Icon { get; set; } // fa-truck

        public string? Description { get; set; }

        public virtual ICollection<ProductProductFeature> Products { get; set; }
            = new List<ProductProductFeature>();
    }

    public class ProductProductFeature
    {
        public int? ProductId { get; set; }
        public Product Product { get; set; }

        public int FeatureId { get; set; }
        public ProductFeature Feature { get; set; }

        public string? Value { get; set; }
    }
}
