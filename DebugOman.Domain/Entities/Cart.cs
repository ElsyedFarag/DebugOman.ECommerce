namespace DebugOman.Domain.Entities
{
    public class Cart
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CustomerId { get; set; }
        public bool IsCheckedOut { get; set; } = false;
        public string? AppliedCouponCode { get; set; }
        public int? AppliedCouponId { get; set; }
        public decimal CouponDiscount { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [ForeignKey("AppliedCouponId")]
        public virtual Coupon? AppliedCoupon { get; set; }
        public virtual ICollection<CartItem> Items { get; set; } = new List<CartItem>();
    }

    public class CartItem
    {
        [Key]
        public int Id { get; set; }

        public int CartId { get; set; }

        [ForeignKey(nameof(CartId))]
        public virtual Cart? Cart { get; set; }

        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        // حقول Variant
        public int? VariantId { get; set; }

        [MaxLength(200)]
        public string? VariantNameSnapshot { get; set; }

        [MaxLength(50)]
        public string? VariantSkuSnapshot { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProductNameSnapshot { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}