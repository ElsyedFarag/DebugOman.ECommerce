using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.DTOs.Products
{
    // DTOs/ProductDetailsDto.cs
    using System;
    using System.Collections.Generic;

    namespace DebugOman.API.DTOs
    {
        public class ProductDetailsDto
        {
            public int Id { get; set; }
            public string Sku { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Slug { get; set; } = string.Empty;
            public string? ShortDescription { get; set; }
            public string? LongDescription { get; set; }

            // السعر
            public decimal Price { get; set; }
            public decimal? OldPrice { get; set; }
            public decimal CompareAtPrice { get; set; }
            public decimal CostPerUnit { get; set; }
            public decimal DiscountPercentage { get; set; }
            public DateTime? DiscountStartDate { get; set; }
            public DateTime? DiscountEndDate { get; set; }
            public bool HasActiveDiscount { get; set; }

            // الحالة
            public string Condition { get; set; } = string.Empty;
            public bool IsActive { get; set; }
            public bool IsPublished { get; set; }
            public bool IsFeatured { get; set; }
            public bool IsDigital { get; set; }
            public bool AllowPreOrder { get; set; }
            public bool AllowBackOrder { get; set; }

            // التصنيف والعلامة التجارية
            public string CategoryName { get; set; } = string.Empty;
            public int? CategoryId { get; set; }
            public string BrandName { get; set; } = string.Empty;
            public int? BrandId { get; set; }

            // التقييمات
            public double AverageRating { get; set; }
            public int RatingsCount { get; set; }
            public List<ProductRatingDto> Ratings { get; set; } = new();

            // المخزون
            public int TotalAvailableStock { get; set; }
            public int TotalQuantity { get; set; }
            public int TotalReservedQuantity { get; set; }
            public int TotalSoldQuantity { get; set; }
            public string StockStatus { get; set; } = string.Empty;
            public bool IsInStock { get; set; }
            public bool IsLowStock { get; set; }
            public string DeliveryMessage { get; set; } = string.Empty;
            public List<InventoryDto> Inventories { get; set; } = new();

            // الصور
            public string? PrimaryImageUrl { get; set; }
            public string? PrimaryThumbnailUrl { get; set; }
            public List<ProductImageDto> Images { get; set; } = new();

            // المتغيرات
            public List<ProductVariantDto> Variants { get; set; } = new();

            // العلامات (Tags)
            public List<string> Tags { get; set; } = new();

            // الميزات
            public List<ProductFeatureDto> Features { get; set; } = new();

            // SEO
            public string? MetaTitle { get; set; }
            public string? MetaDescription { get; set; }
            public string? MetaKeywords { get; set; }

            // بيانات الإنشاء والتحديث
            public string? CreatedBy { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
        }

        public class ProductRatingDto
        {
            public int Id { get; set; }
            public int Stars { get; set; }
            public string? Comment { get; set; }
            public string? ReviewerName { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        public class InventoryDto
        {
            public int Id { get; set; }
            public string? Location { get; set; }
            public int Quantity { get; set; }
            public string StockStatus { get; set; }
            public int AvailableQuantity { get; set; }
            public int ReservedQuantity { get; set; }
            public int SoldQuantity { get; set; }
            public int MinimumStockThreshold { get; set; }
        }

        public class ProductImageDto
        {
            public int Id { get; set; }
            public string ImageUrl { get; set; } = string.Empty;
            public string? ThumbnailUrl { get; set; }
            public string? MediumUrl { get; set; }
            public string? AltText { get; set; }
            public int DisplayOrder { get; set; }
            public bool IsPrimary { get; set; }
        }

        public class ProductVariantDto
        {
            public int Id { get; set; }
            public string Sku { get; set; } = string.Empty;
            public string? VariantName { get; set; }
            public string? AttributesJson { get; set; }
            public decimal PriceAdjustment { get; set; }
            public int Quantity { get; set; }
            public int ReservedQuantity { get; set; }
            public int AvailableQuantity { get; set; }
            public string? ImageUrl { get; set; }
        }

    }
}
