using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Products
{
    public class ProductViewModel
    {
        public int? Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public string? LongDescription { get; set; }
        public decimal Price { get; set; }
        public decimal CompareAtPrice { get; set; }
        public decimal CostPerUnit { get; set; }
        public decimal DiscountPercentage { get; set; }
        public DateTime? DiscountStartDate { get; set; }
        public DateTime? DiscountEndDate { get; set; }
        public ProductCondition Condition { get; set; }
        public bool IsActive { get; set; }
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsDigital { get; set; }
        public bool AllowPreOrder { get; set; }
        public bool AllowBackOrder { get; set; }
        public int? BrandId { get; set; }
        public string? BrandName { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
        // Calculated properties
        public bool HasActiveDiscount { get; set; }
        public decimal DiscountedPrice { get; set; }
        public int? StockQuantity { get; set; }
        public string? StockStatus { get; set; }
        public double AverageRating { get; set; }
        public int RatingsCount { get; set; }
        public string? PrimaryImageUrl { get; set; }
        public string? PrimaryThumbnailUrl { get; set; }
    }
}