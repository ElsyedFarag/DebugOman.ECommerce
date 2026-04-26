namespace DebugOman.Domain.Entities
{
    public class DeliveryNote
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        [Display(Name = "Delivery Note Number")]
        public string DeliveryNoteNumber { get; set; } = string.Empty;

        // الربط مع Quotation (اختياري، يمكن أن يكون التسليم من أمر بيع أو عرض سعر مباشرة)
        [ForeignKey(nameof(Quotation))]
        public int? QuotationId { get; set; }
        public virtual Quotation? Quotation { get; set; }

        [Required]
        [ForeignKey(nameof(Customer))]
        public int CustomerId { get; set; }
        public virtual Customer? Customer { get; set; }

        [ForeignKey(nameof(Employee))]
        public int? PreparedById { get; set; }
        public virtual Employee? PreparedBy { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Delivery Date")]
        public DateTime DeliveryDate { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        [Display(Name = "Expected Delivery Date")]
        public DateTime? ExpectedDeliveryDate { get; set; }

        [MaxLength(500)]
        [Display(Name = "Shipping Address")]
        public string? ShippingAddress { get; set; }

        [MaxLength(200)]
        [Display(Name = "Tracking Number")]
        public string? TrackingNumber { get; set; }

        [MaxLength(100)]
        [Display(Name = "Carrier")]
        public string? Carrier { get; set; }

        [Required]
        public DeliveryNoteStatus Status { get; set; } = DeliveryNoteStatus.Pending;

        [MaxLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        [Display(Name = "Is Fully Delivered")]
        public bool IsFullyDelivered { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Received At")]
        public DateTime? ReceivedAt { get; set; }

        [MaxLength(200)]
        [Display(Name = "Received By")]
        public string? ReceivedBy { get; set; }

        // Soft Delete & Audit
        [Display(Name = "IsDeleted")]
        public bool IsDeleted { get; set; } = false;

        [DataType(DataType.DateTime)]
        [Display(Name = "Deleted At")]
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
        public virtual ICollection<DeliveryNoteItem> Items { get; set; } = new List<DeliveryNoteItem>();
    }
}


