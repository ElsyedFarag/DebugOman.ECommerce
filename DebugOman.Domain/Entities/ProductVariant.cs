namespace DebugOman.Domain.Entities
{
    public class ProductVariant
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [Required(ErrorMessage = "Variant SKU is required")]
        [MaxLength(50)]
        public string Sku { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? VariantName { get; set; }

        [MaxLength(2000)]
        public string? AttributesJson { get; set; }

        [Range(0, int.MaxValue)]
        public int ReservedQuantity { get; set; } = 0;

        [DataType(DataType.Currency)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PriceAdjustment { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [NotMapped]
        public int AvailableQuantity => Quantity - ReservedQuantity;

        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public bool Reserve(int quantity)
        {
            if (AvailableQuantity < quantity)
                return false;

            ReservedQuantity += quantity;
            return true;
        }

        public void ReleaseReservation(int quantity)
        {
            ReservedQuantity = Math.Max(0, ReservedQuantity - quantity);
        }

        public void ConfirmReservation(int quantity)
        {
            if (ReservedQuantity < quantity)
                throw new InvalidOperationException("Cannot confirm more than reserved");

            Quantity -= quantity;
            ReservedQuantity -= quantity;
        }
    }
}