namespace DebugOman.Domain.Entities
{
    public class Wishlist
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CustomerId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<WishlistItem> Items { get; set; } = new List<WishlistItem>();
    }

    public class WishlistItem
    {
        [Key]
        public int Id { get; set; }

        public int WishlistId { get; set; }

        [ForeignKey(nameof(WishlistId))]
        public virtual Wishlist? Wishlist { get; set; }

        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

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
        public decimal PriceSnapshot { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}