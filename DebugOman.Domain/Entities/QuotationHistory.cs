namespace DebugOman.Domain.Entities
{
    public class QuotationHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(Quotation))]
        public int QuotationId { get; set; }
        public virtual Quotation? Quotation { get; set; }

        [Required]
        [EnumDataType(typeof(QuotationStatus))]
        public QuotationStatus PreviousStatus { get; set; }

        [Required]
        [EnumDataType(typeof(QuotationStatus))]
        public QuotationStatus NewStatus { get; set; }

        [MaxLength(500)]
        public string? ChangeNote { get; set; }

        [MaxLength(100)]
        public string? ChangedBy { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? IpAddress { get; set; }

        [MaxLength(500)]
        public string? UserAgent { get; set; }
    }
}


