
namespace DebugOman.Domain.Entities
{
    public class QuotationTemplate
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DefaultDiscountPercentage { get; set; }

        [MaxLength(1000)]
        public string? DefaultTermsAndConditions { get; set; }

        public int DefaultValidityDays { get; set; } = 30;

        public bool IsActive { get; set; } = true;

        public int? CreatedByEmployeeId { get; set; }

        [ForeignKey(nameof(CreatedByEmployeeId))]
        public virtual Employee? CreatedByEmployee { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<QuotationTemplateItem> TemplateItems { get; set; } = new List<QuotationTemplateItem>();
    }
}