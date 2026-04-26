namespace DebugOman.Domain.Entities
{
    public class QuotationItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(Quotation))]
        public int QuotationId { get; set; }
        public virtual Quotation? Quotation { get; set; }

        // Product info (manual entry)
        public int? ProductId { get; set; }
        public virtual Product? Product { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? ProductSku { get; set; }

        [MaxLength(500)]
        public string? ProductDescription { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; } = 1;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal DiscountPerUnit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice => (UnitPrice - DiscountPerUnit) * Quantity;

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        public decimal LineDiscountPercentage { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal LineDiscountAmount { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        public bool IsFromProductCatalog => ProductId.HasValue && ProductId > 0;
        public bool IsManualEntry => !ProductId.HasValue || ProductId == 0;

        public decimal GetEffectiveUnitPrice()
        {
            return UnitPrice - DiscountPerUnit;
        }

        public decimal GetLineTotalAfterDiscount()
        {
            var lineTotal = (UnitPrice - DiscountPerUnit) * Quantity;
            if (LineDiscountPercentage > 0)
            {
                LineDiscountAmount = lineTotal * (LineDiscountPercentage / 100);
                return lineTotal - LineDiscountAmount;
            }
            return lineTotal;
        }
    }
}


