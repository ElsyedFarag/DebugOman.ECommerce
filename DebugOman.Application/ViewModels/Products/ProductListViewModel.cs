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

    public class ProductCreateViewModel
    {
        [Required(ErrorMessage = "SKU is required")]
        [MaxLength(50)]
        public string Sku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product name is required")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Slug { get; set; }

        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        public string? LongDescription { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CompareAtPrice { get; set; }

        [Range(0, double.MaxValue)]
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

        // Select Lists
        public SelectList? CategoriesList { get; set; }
        public SelectList? BrandsList { get; set; }
        public SelectList? ConditionsList { get; set; }
    }

    public class ProductUpdateViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "SKU is required")]
        [MaxLength(50)]
        public string Sku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product name is required")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Slug { get; set; }

        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        public string? LongDescription { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CompareAtPrice { get; set; }

        [Range(0, double.MaxValue)]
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
        public string? ContentType { get; set; }
        public DateTime CreatedAt { get; set; }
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
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Variant SKU is required")]
        [MaxLength(50)]
        public string Sku { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? VariantName { get; set; }

        public Dictionary<string, string>? Attributes { get; set; }

        [Range(-1000000, 1000000)]
        public decimal PriceAdjustment { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [MaxLength(500)]
        public string? ImageUrl { get; set; }
    }

    public class ProductListViewModel
    {
        public IEnumerable<ProductViewModel> Products { get; set; } = new List<ProductViewModel>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
        public int? CategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }

    public class UploadImagesViewModel
    {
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
    }
}