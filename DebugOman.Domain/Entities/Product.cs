using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DebugOman.Domain.Enums;

namespace DebugOman.Domain.Entities
{

    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "SKU is required")]
        [MaxLength(50, ErrorMessage = "SKU cannot exceed 50 characters")]
        [MinLength(3, ErrorMessage = "SKU must be at least 3 characters")]
        public string Sku { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        [MaxLength(200, ErrorMessage = "Product name cannot exceed 200 characters")]
        public string Name { get; set; }

        [Required]
        [MaxLength(250)]
        [RegularExpression(@"^[a-z0-9-]+$", ErrorMessage = "Slug can only contain lowercase letters, numbers, and hyphens")]
        public string Slug { get; set; }

        [MaxLength(500)]
        public string ShortDescription { get; set; }

        public string LongDescription { get; set; }

        // Pricing
        [Range(0, double.MaxValue, ErrorMessage = "Price must be positive")]
        [DataType(DataType.Currency)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue)]
        [DataType(DataType.Currency)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CompareAtPrice { get; set; }

        [Range(0, double.MaxValue)]
        [DataType(DataType.Currency)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CostPerUnit { get; set; }

        // Discount
        [Range(0, 100, ErrorMessage = "Discount percentage must be between 0 and 100")]
        public decimal DiscountPercentage { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DiscountStartDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DiscountEndDate { get; set; }

        // حالة المنتج
        [EnumDataType(typeof(ProductCondition))]
        public ProductCondition Condition { get; set; } = ProductCondition.New;

        public bool IsActive { get; set; } = true;
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsDigital { get; set; }

        // علاقات
        public int? BrandId { get; set; }

        [ForeignKey(nameof(BrandId))]
        public virtual Brand? Brand { get; set; }

        public int? CategoryId { get; set; }

        [ForeignKey(nameof(CategoryId))]
        public virtual Category? Category { get; set; }

        public virtual ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
        public virtual ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
        public virtual ICollection<ProductTag> Tags { get; set; } = new List<ProductTag>();
        public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
        public ICollection<ProductSupplier> ProductSuppliers { get; set; } = new List<ProductSupplier>();
        // SEO
        [MaxLength(100)]
        public string MetaTitle { get; set; }

        [MaxLength(300)]
        public string MetaDescription { get; set; }

        [MaxLength(200)]
        public string MetaKeywords { get; set; }

        // Soft Delete
        public bool IsDeleted { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DeletedAt { get; set; }

        // Audit
        [MaxLength(100)]
        public string CreatedBy { get; set; }

        [MaxLength(100)]
        public string UpdatedBy { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        // 🔥 Logic بسيط فقط
        public bool HasActiveDiscount()
        {
            return DiscountPercentage > 0 &&
                   DiscountStartDate <= DateTime.UtcNow &&
                   DiscountEndDate >= DateTime.UtcNow;
        }

        public decimal GetDiscountedPrice()
        {
            if (!HasActiveDiscount()) return Price;
            return Price - (Price * DiscountPercentage / 100);
        }
    }
}