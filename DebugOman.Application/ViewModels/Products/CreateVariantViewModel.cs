using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Products
{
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

    public class ProductFeatureViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Description { get; set; }
        public string? Value { get; set; } // Value for product-specific feature
    }

    public class CreateProductFeatureViewModel
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Icon { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }
    }

    public class UpdateProductFeatureViewModel
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Icon { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }
    }

    public class AssignFeatureToProductViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int FeatureId { get; set; }

        [MaxLength(500)]
        public string? Value { get; set; }
    }

    public class ProductFeaturesListViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public List<ProductFeatureAssignmentViewModel> AssignedFeatures { get; set; } = new();
        public List<ProductFeatureViewModel> AvailableFeatures { get; set; } = new();
    }

    public class ProductFeatureAssignmentViewModel
    {
        public int FeatureId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Description { get; set; }
        public string? Value { get; set; }
    }
}