using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Products
{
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
}