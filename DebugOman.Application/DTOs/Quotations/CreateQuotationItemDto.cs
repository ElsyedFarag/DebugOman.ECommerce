using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.DTOs.Quotations
{
    public class CreateQuotationItemDto
    {
        public int? ProductId { get; set; }
        public bool IsManualProduct { get; set; }

        [MaxLength(200)]
        public string? ManualProductName { get; set; }

        [MaxLength(100)]
        public string? ManualProductSku { get; set; }

        [MaxLength(500)]
        public string? ManualProductDescription { get; set; }

        public int? VariantId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal UnitPrice { get; set; }

        public decimal? SpecialPrice { get; set; }
        public decimal LineDiscountPercentage { get; set; }
        public string? Notes { get; set; }
        public int? ExpectedDeliveryDays { get; set; }
        public decimal? EstimatedCostPerUnit { get; set; }
        public string? ProductImageUrl { get; set; }
    }
}