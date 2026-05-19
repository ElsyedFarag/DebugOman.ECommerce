
namespace DebugOman.Domain.Entities
{
    public class QuotationHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int QuotationId { get; set; }

        [ForeignKey(nameof(QuotationId))]
        public virtual Quotation Quotation { get; set; } = null!;

        [Required]
        public QuotationStatus OldStatus { get; set; }

        [Required]
        public QuotationStatus NewStatus { get; set; }

        [MaxLength(500)]
        public string? ChangeReason { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        public int? ChangedByEmployeeId { get; set; }

        [ForeignKey(nameof(ChangedByEmployeeId))]
        public virtual Employee? ChangedByEmployee { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? IpAddress { get; set; }

        public bool IsSystemAction { get; set; } = false;
    }
}