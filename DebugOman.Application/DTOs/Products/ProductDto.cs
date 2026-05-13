namespace DebugOman.Application.DTOs.Products
{

    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Sku { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public string Image { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public string Category { get; set; } = "";
        public double Rating { get; set; }
        public int Reviews { get; set; }
        public int Stock { get; set; }
        public int TotalQuantity { get; set; }
        public int TotalReservedQuantity { get; set; }
        public int TotalSoldQuantity { get; set; }
        public string Description { get; set; } = "";


        public string StockStatus { get; set; } = string.Empty;
        public string DeliveryMessage { get; set; } = string.Empty;
        public bool IsInStock { get; set; }
        public bool IsLowStock { get; set; }
        public bool CanBeOrdered { get; set; }

        public List<ProductFeatureDto> Features { get; set; } = new();
    }
    public class ProductFeatureDto
    {
        public string Name { get; set; } = "";
        public string? Icon { get; set; }
        public string? Value { get; set; }
    }
}
