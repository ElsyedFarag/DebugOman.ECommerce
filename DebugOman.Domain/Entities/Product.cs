namespace DebugOman.Domain.Entities
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "SKU is required")]
        [MaxLength(50, ErrorMessage = "SKU cannot exceed 50 characters")]
        [MinLength(3, ErrorMessage = "SKU must be at least 3 characters")]
        public string Sku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product name is required")]
        [MaxLength(200, ErrorMessage = "Product name cannot exceed 200 characters")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(250)]
        [RegularExpression(@"^[a-z0-9-]+$", ErrorMessage = "Slug can only contain lowercase letters, numbers, and hyphens")]
        public string Slug { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        public string? LongDescription { get; set; }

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

        [Range(0, 100, ErrorMessage = "Discount percentage must be between 0 and 100")]
        public decimal DiscountPercentage { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DiscountStartDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DiscountEndDate { get; set; }

        public ProductCondition Condition { get; set; } = ProductCondition.New;

        public bool IsActive { get; set; } = true;
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsDigital { get; set; }
        public bool AllowPreOrder { get; set; }
        public bool AllowBackOrder { get; set; }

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
        public virtual ICollection<ProductSupplier> ProductSuppliers { get; set; } = new List<ProductSupplier>();
        public virtual ICollection<ProductRating> Ratings { get; set; } = new List<ProductRating>();
        public virtual ICollection<ProductProductFeature> Features { get; set; }
            = new List<ProductProductFeature>();
        [MaxLength(100)]
        public string? MetaTitle { get; set; }

        [MaxLength(300)]
        public string? MetaDescription { get; set; }

        [MaxLength(200)]
        public string? MetaKeywords { get; set; }

        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        [MaxLength(100)]
        public string? CreatedBy { get; set; }

        [MaxLength(100)]
        public string? UpdatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public bool HasActiveDiscount()
        {
            // لا يوجد خصم إذا كانت النسبة 0 أو أقل
            if (DiscountPercentage <= 0)
                return false;

            var now = DateTime.UtcNow;

            // إذا كان هناك تاريخ بداية ولم يحن الوقت بعد -> لا يوجد خصم
            if (DiscountStartDate.HasValue && DiscountStartDate.Value > now)
                return false;

            // إذا كان هناك تاريخ نهاية وانتهى -> لا يوجد خصم
            if (DiscountEndDate.HasValue && DiscountEndDate.Value < now)
                return false;

            // جميع الشروط تحققت -> يوجد خصم فعال
            return true;
        }

        public decimal GetDiscountedPrice()
        {
            if (!HasActiveDiscount())
                return Price;

            return Price - (Price * DiscountPercentage / 100);
        }

        public int GetTotalAvailableStock()
        {
            if (Inventories == null || !Inventories.Any())
                return 0;

            return Inventories.Sum(i => i.AvailableQuantity);
        }

        public int GetTotalQuantity()
        {
            if (Inventories == null || !Inventories.Any())
                return 0;

            return Inventories.Sum(i => i.Quantity);
        }

        public int GetTotalReservedQuantity()
        {
            if (Inventories == null || !Inventories.Any())
                return 0;

            return Inventories.Sum(i => i.ReservedQuantity);
        }

        public int GetTotalSoldQuantity()
        {
            if (Inventories == null || !Inventories.Any())
                return 0;

            return Inventories.Sum(i => i.SoldQuantity);
        }

        public StockStatus GetStockStatus()
        {
            var totalStock = GetTotalAvailableStock();

            // حساب الحد الأدنى من المخزون
            int threshold = 5;
            if (Inventories != null && Inventories.Any())
            {
                threshold = Inventories.Sum(i => i.MinimumStockThreshold);
            }

            if (totalStock > 0)
            {
                return totalStock <= threshold ? StockStatus.LowStock : StockStatus.InStock;
            }

            if (AllowPreOrder)
                return StockStatus.PreOrder;

            if (AllowBackOrder)
                return StockStatus.BackOrder;

            return StockStatus.OutOfStock;
        }

        public bool IsInStock()
        {
            return GetTotalAvailableStock() > 0;
        }

        public bool IsLowStock()
        {
            var totalStock = GetTotalAvailableStock();
            if (totalStock <= 0) return false;

            int threshold = 5;
            if (Inventories != null && Inventories.Any())
            {
                threshold = Inventories.Sum(i => i.MinimumStockThreshold);
            }

            return totalStock <= threshold;
        }

        public bool IsUnavailable()
        {
            return !IsInStock() && !AllowPreOrder && !AllowBackOrder;
        }

        public decimal GetProfitMargin()
        {
            return Price - CostPerUnit;
        }

        public decimal GetProfitMarginPercentage()
        {
            if (CostPerUnit == 0) return 0;
            return (GetProfitMargin() / CostPerUnit) * 100;
        }

        public double GetAverageRating()
        {
            if (Ratings == null || !Ratings.Any())
                return 0;

            return Ratings.Average(r => r.Stars);
        }

        public int GetRatingsCount()
        {
            return Ratings?.Count ?? 0;
        }

        public string? GetPrimaryImageUrl()
        {
            return Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl;
        }

        public string? GetPrimaryThumbnailUrl()
        {
            return Images?.FirstOrDefault(i => i.IsPrimary)?.ThumbnailUrl;
        }

        public bool CanBeOrdered()
        {
            return IsActive && IsPublished && !IsDeleted && (IsInStock() || AllowPreOrder || AllowBackOrder);
        }

        public string GetDeliveryMessage()
        {
            var status = GetStockStatus();

            return status switch
            {
                StockStatus.InStock => "✅ In Stock - Ships within 24 hours",
                StockStatus.LowStock => "⚠️ Low Stock - Order soon",
                StockStatus.PreOrder => "📦 Pre-Order Available",
                StockStatus.BackOrder => "🔄 Back Order Available",
                StockStatus.OutOfStock => "❌ Out of Stock",
                _ => "📞 Contact for availability"
            };
        }
    }
}