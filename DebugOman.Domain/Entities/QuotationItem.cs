
namespace DebugOman.Domain.Entities
{
    public class QuotationItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int QuotationId { get; set; }

        [ForeignKey(nameof(QuotationId))]
        public virtual Quotation Quotation { get; set; } = null!;

        public int? ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        public bool IsManualProduct { get; set; } = false;

        [MaxLength(200)]
        public string? ManualProductName { get; set; }

        [MaxLength(100)]
        public string? ManualProductSku { get; set; }

        [MaxLength(500)]
        public string? ManualProductDescription { get; set; }

        public int? VariantId { get; set; }

        [MaxLength(200)]
        public string? VariantNameSnapshot { get; set; }

        [MaxLength(50)]
        public string? VariantSkuSnapshot { get; set; }

        [MaxLength(200)]
        public string? ProductNameSnapshot { get; set; }

        [MaxLength(50)]
        public string? ProductSkuSnapshot { get; set; }

        [MaxLength(500)]
        public string? ProductDescriptionSnapshot { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? SpecialPrice { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal LineDiscountPercentage { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal LineDiscountAmount { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public int? ExpectedDeliveryDays { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? EstimatedCostPerUnit { get; set; }

        [MaxLength(500)]
        public string? ProductImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public decimal GetFinalPrice()
        {
            if (SpecialPrice.HasValue && SpecialPrice.Value > 0)
                return SpecialPrice.Value * Quantity;

            var baseTotal = UnitPrice * Quantity;
            return baseTotal - LineDiscountAmount - baseTotal * LineDiscountPercentage / 100;
        }

        public string GetDisplayName()
        {
            if (IsManualProduct)
                return ManualProductName ?? "Manual Product";

            return ProductNameSnapshot ?? Product?.Name ?? "Unknown Product";
        }

        public string GetDisplaySku()
        {
            if (IsManualProduct)
                return ManualProductSku ?? "N/A";

            return ProductSkuSnapshot ?? Product?.Sku ?? "N/A";
        }

        public decimal? GetProfitEstimate()
        {
            if (EstimatedCostPerUnit.HasValue && EstimatedCostPerUnit.Value > 0)
            {
                var finalUnitPrice = SpecialPrice ?? UnitPrice;
                return (finalUnitPrice - EstimatedCostPerUnit.Value) * Quantity;
            }

            return null;
        }
    }
}