using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class ConfirmDeliveryViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string ReceivedBy { get; set; } = string.Empty;
    }
}
