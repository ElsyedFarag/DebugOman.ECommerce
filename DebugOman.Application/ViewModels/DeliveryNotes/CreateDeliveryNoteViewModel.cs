using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class CreateDeliveryNoteViewModel
    {
        [Display(Name = "Quotation")]
        public int? QuotationId { get; set; }

        [Required]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [Display(Name = "Prepared By")]
        public int? PreparedById { get; set; }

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

        [MaxLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        public List<CreateDeliveryNoteItemViewModel> Items { get; set; } = new();
    }
}
