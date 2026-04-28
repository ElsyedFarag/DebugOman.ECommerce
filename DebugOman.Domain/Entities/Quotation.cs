namespace DebugOman.Domain.Entities
{
    public class Quotation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        [Display(Name = "Quotation Number")]
        public string QuotationNumber { get; set; } = string.Empty;

        [Display(Name = "Quotation Type")]
        public QuotationType Type { get; set; } = QuotationType.Standard;

        // العلاقات الأساسية
        [Required]
        [ForeignKey(nameof(Customer))]
        public int CustomerId { get; set; }

        [Display(Name = "Customer")]
        public virtual Customer? Customer { get; set; }

        [ForeignKey(nameof(Employee))]
        public int? SalesPersonId { get; set; }

        [Display(Name = "Sales Person")]
        public virtual Employee? SalesPerson { get; set; }

        // التواريخ
        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Quotation Date")]
        public DateTime QuotationDate { get; set; } = DateTime.UtcNow;

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Valid Until")]
        public DateTime ValidUntil { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Sent Date")]
        public DateTime? SentDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Accepted Date")]
        public DateTime? AcceptedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Accepted Date")]
        public DateTime? RejectedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Expiry Date")]
        public DateTime? ExpiryDate { get; set; }

        // الحالة
        [Required]
        [EnumDataType(typeof(QuotationStatus))]
        [Display(Name = "Status")]
        public QuotationStatus Status { get; set; } = QuotationStatus.Draft;

        [MaxLength(100)]
        [Display(Name = "Delivery Status")]
        public string? DeliveryStatus { get; set; }
        // المبالغ المالية
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Subtotal")]
        public decimal Subtotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Discount Amount")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        [Display(Name = "Discount Percentage")]
        public decimal DiscountPercentage { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Tax Amount")]
        public decimal TaxAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        [Display(Name = "Tax Rate")]
        public decimal TaxRate { get; set; } = 15;

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Shipping Cost")]
        public decimal ShippingCost { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Total Amount")]
        public decimal TotalAmount { get; set; }

        // ملاحظات
        [MaxLength(500)]
        [Display(Name = "Customer Notes")]
        public string? CustomerNotes { get; set; }

        [MaxLength(500)]
        [Display(Name = "Internal Notes")]
        public string? InternalNotes { get; set; }

        [MaxLength(1000)]
        [Display(Name = "Terms and Conditions")]
        public string? TermsAndConditions { get; set; }

        [MaxLength(200)]
        [Display(Name = "Payment Terms")]
        public string? PaymentTerms { get; set; }

        [MaxLength(200)]
        [Display(Name = "Delivery Terms")]
        public string? DeliveryTerms { get; set; }

        [MaxLength(200)]
        [Display(Name = "Delivery Address")]
        public string? DeliveryAddress { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Is Deleted")]
        public bool IsDeleted { get; set; } = false;

        [DataType(DataType.DateTime)]
        [Display(Name = "Deleted At")]
        public DateTime? DeletedAt { get; set; }

        [MaxLength(100)]
        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        [MaxLength(100)]
        [Display(Name = "Updated By")]
        public string? UpdatedBy { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public virtual ICollection<QuotationItem> Items { get; set; } = new List<QuotationItem>();
        public virtual ICollection<QuotationHistory> Histories { get; set; } = new List<QuotationHistory>();
        public void CalculateTotals()
        {
            if (Items == null || !Items.Any())
            {
                Subtotal = 0;
                DiscountAmount = 0;
                TaxAmount = 0;
                TotalAmount = ShippingCost;
                return;
            }

            // Calculate subtotal from items
            Subtotal = Items.Sum(i => i.TotalPrice);

            // Calculate discount amount based on percentage
            if (DiscountPercentage > 0)
            {
                DiscountAmount = Subtotal * (DiscountPercentage / 100);
            }
            else
            {
                DiscountAmount = 0;
            }

            // Calculate after discount
            var afterDiscount = Subtotal - DiscountAmount;

            // Calculate tax
            TaxAmount = afterDiscount * (TaxRate / 100);

            // Calculate final total
            TotalAmount = afterDiscount + TaxAmount + ShippingCost;
        }

        public bool IsValid()
        {
            return ValidUntil >= DateTime.UtcNow && !IsDeleted;
        }

        public bool CanBeConvertedToOrder()
        {
            return Status == QuotationStatus.Accepted && IsValid();
        }
    }
}


