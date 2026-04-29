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

        [Range(0, 100, ErrorMessage = "Discount percentage must be between 0 and 100")]
        public decimal DiscountPercentage { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DiscountStartDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DiscountEndDate { get; set; }

        // Product Condition
        public ProductCondition Condition { get; set; } = ProductCondition.New;

        // Status Flags
        public bool IsActive { get; set; } = true;
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsDigital { get; set; }

        // Order Flags
        public bool AllowPreOrder { get; set; }
        public bool AllowBackOrder { get; set; }

        // Relationships
        public int? BrandId { get; set; }
        [ForeignKey(nameof(BrandId))]
        public virtual Brand? Brand { get; set; }

        public int? CategoryId { get; set; }
        [ForeignKey(nameof(CategoryId))]
        public virtual Category? Category { get; set; }

        // Collections
        public virtual ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
        public virtual ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
        public virtual ICollection<ProductTag> Tags { get; set; } = new List<ProductTag>();
        public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
        public virtual ICollection<ProductSupplier> ProductSuppliers { get; set; } = new List<ProductSupplier>();
        public virtual ICollection<ProductRating> Ratings { get; set; } = new List<ProductRating>();

        // SEO
        [MaxLength(100)]
        public string? MetaTitle { get; set; }

        [MaxLength(300)]
        public string? MetaDescription { get; set; }

        [MaxLength(200)]
        public string? MetaKeywords { get; set; }

        // Soft Delete
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Audit
        [MaxLength(100)]
        public string? CreatedBy { get; set; }

        [MaxLength(100)]
        public string? UpdatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Check if product has an active discount
        /// </summary>
        public bool HasActiveDiscount()
        {
            var now = DateTime.UtcNow;
            return DiscountPercentage > 0 &&
                   DiscountStartDate.HasValue && DiscountStartDate.Value <= now &&
                   DiscountEndDate.HasValue && DiscountEndDate.Value >= now;
        }

        /// <summary>
        /// Get the discounted price if discount is active
        /// </summary>
        public decimal GetDiscountedPrice()
        {
            if (!HasActiveDiscount())
                return Price;

            return Price - (Price * DiscountPercentage / 100);
        }

        /// <summary>
        /// Get total available stock from all inventories
        /// </summary>
        public int GetTotalAvailableStock()
        {
            return Inventories?.Sum(i => i.AvailableQuantity) ?? 0;
        }

        /// <summary>
        /// Get total quantity from all inventories
        /// </summary>
        public int GetTotalQuantity()
        {
            return Inventories?.Sum(i => i.Quantity) ?? 0;
        }

        /// <summary>
        /// Get total reserved quantity from all inventories
        /// </summary>
        public int GetTotalReservedQuantity()
        {
            return Inventories?.Sum(i => i.ReservedQuantity) ?? 0;
        }

        /// <summary>
        /// Get total sold quantity from all inventories
        /// </summary>
        public int GetTotalSoldQuantity()
        {
            return Inventories?.Sum(i => i.SoldQuantity) ?? 0;
        }

        /// <summary>
        /// Get the stock status based on available stock and order flags
        /// </summary>
        public StockStatus GetStockStatus()
        {
            var totalStock = GetTotalAvailableStock();
            var threshold = Inventories?.Sum(i => i.MinimumStockThreshold) ?? 5;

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

        /// <summary>
        /// Check if product is in stock (has available quantity)
        /// </summary>
        public bool IsInStock()
        {
            return GetTotalAvailableStock() > 0;
        }

        /// <summary>
        /// Check if product is low stock
        /// </summary>
        public bool IsLowStock()
        {
            var totalStock = GetTotalAvailableStock();
            var threshold = Inventories?.Sum(i => i.MinimumStockThreshold) ?? 5;
            return totalStock > 0 && totalStock <= threshold;
        }

        /// <summary>
        /// Check if product is out of stock and no pre-order or back-order available
        /// </summary>
        public bool IsUnavailable()
        {
            return !IsInStock() && !AllowPreOrder && !AllowBackOrder;
        }

        /// <summary>
        /// Get profit margin per unit
        /// </summary>
        public decimal GetProfitMargin()
        {
            return Price - CostPerUnit;
        }

        /// <summary>
        /// Get profit margin percentage
        /// </summary>
        public decimal GetProfitMarginPercentage()
        {
            if (CostPerUnit == 0) return 0;
            return (GetProfitMargin() / CostPerUnit) * 100;
        }

        /// <summary>
        /// Get average rating
        /// </summary>
        public double GetAverageRating()
        {
            if (Ratings == null || !Ratings.Any())
                return 0;

            return Ratings.Average(r => r.Stars);
        }

        /// <summary>
        /// Get total number of ratings
        /// </summary>
        public int GetRatingsCount()
        {
            return Ratings?.Count ?? 0;
        }

        /// <summary>
        /// Get primary image URL
        /// </summary>
        public string? GetPrimaryImageUrl()
        {
            return Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl;
        }

        /// <summary>
        /// Get primary thumbnail URL
        /// </summary>
        public string? GetPrimaryThumbnailUrl()
        {
            return Images?.FirstOrDefault(i => i.IsPrimary)?.ThumbnailUrl;
        }

        /// <summary>
        /// Check if product can be ordered
        /// </summary>
        public bool CanBeOrdered()
        {
            return IsActive && IsPublished && !IsDeleted && (IsInStock() || AllowPreOrder || AllowBackOrder);
        }

        /// <summary>
        /// Get expected delivery message based on stock status
        /// </summary>
        public string GetDeliveryMessage()
        {
            var status = GetStockStatus();

            return status switch
            {
                StockStatus.InStock => "In Stock - Ships within 24 hours",
                StockStatus.LowStock => "Low Stock - Order soon",
                StockStatus.PreOrder => "Pre-Order Available",
                StockStatus.BackOrder => "Back Order Available",
                StockStatus.OutOfStock => "Out of Stock",
                _ => "Contact for availability"
            };
        }
    }

}