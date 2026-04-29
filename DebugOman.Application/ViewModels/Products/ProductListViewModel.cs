using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Products
{

    public class ProductViewModel
    {
        public int Id { get; set; }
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
        public bool HasActiveDiscount { get; set; }
        public decimal DiscountedPrice { get; set; }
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
        public string? PrimaryImageUrl { get; set; }
        public string? PrimaryImageThumbnailUrl { get; set; }
        public int? StockQuantity { get; set; }
        public string? StockStatus { get; set; }
        public double AverageRating { get; set; }
        public int RatingsCount { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // خصائص إضافية للـ Stock Status
        public bool IsPreOrderAvailable { get; set; }
        public bool IsBackOrderAvailable { get; set; }
    }

    public class ProductCreateViewModel
    {
        [Required(ErrorMessage = "SKU is required")]
        [MaxLength(50)]
        [MinLength(3)]
        public string Sku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product name is required")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250)]
        [RegularExpression(@"^[a-z0-9-]*$", ErrorMessage = "Slug can only contain lowercase letters, numbers, and hyphens")]
        public string? Slug { get; set; }

        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        public string? LongDescription { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CompareAtPrice { get; set; }

        public decimal CostPerUnit { get; set; }

        [Range(0, 100)]
        public decimal DiscountPercentage { get; set; }

        public DateTime? DiscountStartDate { get; set; }
        public DateTime? DiscountEndDate { get; set; }

        public ProductCondition Condition { get; set; } = ProductCondition.New;
        public bool IsActive { get; set; } = true;
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsDigital { get; set; }
        public bool AllowPreOrder { get; set; }
        public bool AllowBackOrder { get; set; }

        public int? BrandId { get; set; }
        public int? CategoryId { get; set; }

        [MaxLength(100)]
        public string? MetaTitle { get; set; }

        [MaxLength(300)]
        public string? MetaDescription { get; set; }

        [MaxLength(200)]
        public string? MetaKeywords { get; set; }

        public string? CreatedBy { get; set; }
        public bool AddImagesAfterCreate { get; set; }

        public SelectList? CategoriesList { get; set; }
        public SelectList? BrandsList { get; set; }
        public SelectList? ConditionsList { get; set; }
    }

    public class ProductUpdateViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required(ErrorMessage = "SKU is required")]
        [MaxLength(50)]
        [MinLength(3)]
        public string Sku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product name is required")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(250)]
        [RegularExpression(@"^[a-z0-9-]+$")]
        public string Slug { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        public string? LongDescription { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CompareAtPrice { get; set; }

        public decimal CostPerUnit { get; set; }

        [Range(0, 100)]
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
        public int? CategoryId { get; set; }

        [MaxLength(100)]
        public string? MetaTitle { get; set; }

        [MaxLength(300)]
        public string? MetaDescription { get; set; }

        [MaxLength(200)]
        public string? MetaKeywords { get; set; }

        public string? UpdatedBy { get; set; }
    }
    public class ProductListViewModel
    {
        public IEnumerable<ProductViewModel> Products { get; set; } = new List<ProductViewModel>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public string? SearchTerm { get; set; }
        public int? CategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; }
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }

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

    public class CreateVariantViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Variant SKU is required")]
        [MaxLength(50)]
        public string Sku { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? VariantName { get; set; }

        public Dictionary<string, string>? Attributes { get; set; }

        public decimal PriceAdjustment { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [MaxLength(500)]
        public string? ImageUrl { get; set; }
    }

    public class ProductImageViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public string? MediumUrl { get; set; }
        public string? AltText { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsPrimary { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
    }

    public class UploadImagesViewModel
    {
        [Required]
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;
        public List<IFormFile> Images { get; set; } = new();
        public string? GlobalAltText { get; set; }
        public bool SetFirstAsPrimary { get; set; } = true;
    }

    public class RatingStatistics
    {
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
        public int OneStarCount { get; set; }
        public int TwoStarCount { get; set; }
        public int ThreeStarCount { get; set; }
        public int FourStarCount { get; set; }
        public int FiveStarCount { get; set; }

        public double OneStarPercentage => TotalRatings > 0 ? (OneStarCount * 100.0 / TotalRatings) : 0;
        public double TwoStarPercentage => TotalRatings > 0 ? (TwoStarCount * 100.0 / TotalRatings) : 0;
        public double ThreeStarPercentage => TotalRatings > 0 ? (ThreeStarCount * 100.0 / TotalRatings) : 0;
        public double FourStarPercentage => TotalRatings > 0 ? (FourStarCount * 100.0 / TotalRatings) : 0;
        public double FiveStarPercentage => TotalRatings > 0 ? (FiveStarCount * 100.0 / TotalRatings) : 0;
    }

    public class SupplierProductReport
    {
        public string ProductName { get; set; } = string.Empty;
        public string ProductSku { get; set; } = string.Empty;
        public decimal PurchasePrice { get; set; }
        public int MinimumOrderQuantity { get; set; }
        public int LeadTimeDays { get; set; }
        public bool IsPrimary { get; set; }
        public decimal CurrentSellingPrice { get; set; }
        public decimal ProfitMargin { get; set; }
        public int CurrentStock { get; set; }
    }
}