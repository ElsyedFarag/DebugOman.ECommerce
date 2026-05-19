
namespace DebugOman.Domain.Entities
{
    public class Quotation
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string QuotationNumber { get; set; } = string.Empty;

        public int? CustomerId { get; set; }

        [ForeignKey(nameof(CustomerId))]
        public virtual Customer? Customer { get; set; }

        public int? OrderId { get; set; }

        [ForeignKey(nameof(OrderId))]
        public virtual Order? Order { get; set; }

        public int? InvoiceId { get; set; }

        [ForeignKey(nameof(InvoiceId))]
        public virtual Invoice? Invoice { get; set; }

        public int? CreatedByEmployeeId { get; set; }

        [ForeignKey(nameof(CreatedByEmployeeId))]
        public virtual Employee? CreatedByEmployee { get; set; }

        public DateTime QuotationDate { get; set; } = DateTime.UtcNow;
        public DateTime ValidUntil { get; set; } = DateTime.UtcNow.AddDays(30);

        [Required]
        public QuotationStatus Status { get; set; } = QuotationStatus.Draft;

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Tax { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingCost { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal SpecialDiscountPercentage { get; set; }

        [MaxLength(500)]
        public string? SpecialDiscountReason { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        [MaxLength(1000)]
        public string? TermsAndConditions { get; set; }

        public DateTime? FollowUpDate { get; set; }
        public int? FollowUpCount { get; set; } = 0;
        public string? LastFollowUpNotes { get; set; }

        public DateTime? ConvertedToOrderAt { get; set; }
        public DateTime? ConvertedToInvoiceAt { get; set; }

        public string? RejectionReason { get; set; }
        public DateTime? RejectedAt { get; set; }
        public int? RejectedByEmployeeId { get; set; }

        [ForeignKey(nameof(RejectedByEmployeeId))]
        public virtual Employee? RejectedByEmployee { get; set; }

        public bool IsArchived { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? SentAt { get; set; }

        public virtual ICollection<QuotationItem> QuotationItems { get; set; } = new List<QuotationItem>();
        public virtual ICollection<QuotationHistory> History { get; set; } = new List<QuotationHistory>();

        // Methods
        public void GenerateQuotationNumber()
        {
            QuotationNumber = $"QT-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}";
        }

        public bool IsValid()
        {
            return (Status == QuotationStatus.Approved || Status == QuotationStatus.Sent) &&
                   ValidUntil >= DateTime.UtcNow &&
                   !IsArchived;
        }

        public bool CanBeConvertedToOrder()
        {
            return IsValid() && OrderId == null && Status == QuotationStatus.Accepted;
        }

        public bool CanBeConvertedToInvoice()
        {
            return IsValid() && InvoiceId == null && Status == QuotationStatus.Accepted;
        }

        public decimal GetDiscountedTotal()
        {
            if (SpecialDiscountPercentage <= 0)
                return TotalAmount;

            return TotalAmount - (TotalAmount * SpecialDiscountPercentage / 100);
        }

        public int GetDaysLeft()
        {
            if (ValidUntil < DateTime.UtcNow)
                return 0;

            return (ValidUntil - DateTime.UtcNow).Days;
        }

        public string GetValidityStatus()
        {
            var daysLeft = GetDaysLeft();

            if (Status != QuotationStatus.Approved && Status != QuotationStatus.Sent)
                return "Not applicable";

            if (daysLeft <= 0)
                return "Expired";

            if (daysLeft <= 7)
                return "Expiring Soon";

            return "Valid";
        }
    }
}