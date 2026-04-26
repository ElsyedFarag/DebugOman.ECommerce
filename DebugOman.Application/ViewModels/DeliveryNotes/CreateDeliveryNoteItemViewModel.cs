using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class CreateDeliveryNoteItemViewModel
    {
        [Required]
        public int ProductId { get; set; }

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

        public int? QuotationItemId { get; set; }
    }
}
