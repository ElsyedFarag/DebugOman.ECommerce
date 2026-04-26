using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class UpdateDeliveryNoteViewModel
    {
        public int Id { get; set; }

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
    }
}
