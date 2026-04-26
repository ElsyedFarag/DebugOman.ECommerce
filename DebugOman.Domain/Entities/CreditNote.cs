namespace DebugOman.Domain.Entities
{
    public class CreditNote
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        [Display(Name = "Credit Note Number")]
        public string CreditNoteNumber { get; set; } = string.Empty;

        [Required]
        public CreditNoteType CreditNoteType { get; set; } = CreditNoteType.Return;

        // الربط مع Quotation أو DeliveryNote
        [ForeignKey(nameof(Quotation))]
        public int? QuotationId { get; set; }
        public virtual Quotation? Quotation { get; set; }

        [ForeignKey(nameof(DeliveryNote))]
        public int? DeliveryNoteId { get; set; }
        public virtual DeliveryNote? DeliveryNote { get; set; }

        [Required]
        [ForeignKey(nameof(Customer))]
        public int CustomerId { get; set; }
        public virtual Customer? Customer { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Credit Note Date")]
        public DateTime CreditNoteDate { get; set; } = DateTime.UtcNow;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Total Credit Amount")]
        public decimal TotalCreditAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Tax Amount")]
        public decimal TaxAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        public decimal TaxRate { get; set; } = 15;

        [MaxLength(500)]
        [Display(Name = "Reason")]
        public string? Reason { get; set; }

        [Required]
        public CreditNoteStatus Status { get; set; } = CreditNoteStatus.Pending;

        [DataType(DataType.DateTime)]
        [Display(Name = "Approved At")]
        public DateTime? ApprovedAt { get; set; }

        [MaxLength(100)]
        public string? ApprovedBy { get; set; }

        // Soft Delete & Audit
        [Display(Name = "IsDeleted")]
        public bool IsDeleted { get; set; } = false;

        [DataType(DataType.DateTime)]
        public DateTime? DeletedAt { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        [MaxLength(100)]
        public string? CreatedBy { get; set; }

        [MaxLength(100)]
        public string? UpdatedBy { get; set; }

        // Navigation
        public virtual ICollection<CreditNoteItem> Items { get; set; } = new List<CreditNoteItem>();

        public void CalculateTotals()
        {
            var subtotal = Items.Sum(i => i.TotalPrice);
            TaxAmount = subtotal * (TaxRate / 100);
            TotalCreditAmount = subtotal + TaxAmount;
        }
    }
}


