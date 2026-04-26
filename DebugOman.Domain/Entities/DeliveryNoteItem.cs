namespace DebugOman.Domain.Entities
{
    public class DeliveryNoteItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(DeliveryNote))]
        public int DeliveryNoteId { get; set; }
        public virtual DeliveryNote? DeliveryNote { get; set; }

        [ForeignKey(nameof(QuotationItem))]
        public int? QuotationItemId { get; set; }
        public virtual QuotationItem? QuotationItem { get; set; }

        [ForeignKey(nameof(Product))]
        public int ProductId { get; set; }
        public virtual Product? Product { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? ProductSku { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int QuantityDelivered { get; set; }

        [Range(0, int.MaxValue)]
        public int QuantityRemaining { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}


