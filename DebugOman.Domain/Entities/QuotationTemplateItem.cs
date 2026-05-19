
namespace DebugOman.Domain.Entities
{
    public class QuotationTemplateItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int TemplateId { get; set; }

        [ForeignKey(nameof(TemplateId))]
        public virtual QuotationTemplate Template { get; set; } = null!;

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

        [Range(1, int.MaxValue)]
        public int DefaultQuantity { get; set; } = 1;

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal LineDiscountPercentage { get; set; }

        public int SortOrder { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }
    }
}