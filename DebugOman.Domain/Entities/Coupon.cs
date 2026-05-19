namespace DebugOman.Domain.Entities
{
    public class Coupon
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public DiscountType DiscountType { get; set; } = DiscountType.Percentage;

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; } 

        [Column(TypeName = "decimal(18,2)")]
        public decimal? MinimumOrderAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? MaximumDiscountAmount { get; set; } 

        // نطاق الاستخدام
        public CouponScope Scope { get; set; } = CouponScope.AllProducts;

        public int? ProductId { get; set; }

        public int? CategoryId { get; set; }

        public int UsageLimit { get; set; } = 1;
        public int UsedCount { get; set; } = 0; 

        public int? UsageLimitPerUser { get; set; }

        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime? EndDate { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;

        public bool IsFirstOrderOnly { get; set; } = false;
        public bool IsNewUserOnly { get; set; } = false; 

        public bool ExcludeDiscountedProducts { get; set; } = false; 
        public bool ExcludeOnSaleProducts { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }

        [ForeignKey("ProductId")]
        public virtual Product? Product { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category? Category { get; set; }

        public virtual ICollection<CouponUsage> Usages { get; set; } = new List<CouponUsage>();
    }

    public enum DiscountType
    {
        Percentage = 0,   
        FixedAmount = 1 
    }

    public enum CouponScope
    {
        AllProducts = 0,  
        SpecificProduct = 1, 
        SpecificCategory = 2, 
        SpecificBrand = 3    
    }

    public class CouponUsage
    {
        [Key]
        public int Id { get; set; }

        public int CouponId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public int? OrderId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal OrderAmount { get; set; }

        public DateTime UsedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("CouponId")]
        public virtual Coupon? Coupon { get; set; }
    }
}