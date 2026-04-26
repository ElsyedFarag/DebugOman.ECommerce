namespace DebugOman.Domain.Entities
{
    public class CreditNoteItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(CreditNote))]
        public int CreditNoteId { get; set; }
        public virtual CreditNote? CreditNote { get; set; }

        [ForeignKey(nameof(QuotationItem))]
        public int? QuotationItemId { get; set; }
        public virtual QuotationItem? QuotationItem { get; set; }

        [ForeignKey(nameof(DeliveryNoteItem))]
        public int? DeliveryNoteItemId { get; set; }
        public virtual DeliveryNoteItem? DeliveryNoteItem { get; set; }

        [ForeignKey(nameof(Product))]
        public int ProductId { get; set; }
        public virtual Product? Product { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice => UnitPrice * Quantity;

        [MaxLength(500)]
        public string? ReturnReason { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}


