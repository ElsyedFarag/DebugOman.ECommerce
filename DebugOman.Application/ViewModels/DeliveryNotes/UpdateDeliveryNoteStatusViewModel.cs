using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class UpdateDeliveryNoteStatusViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required]
        public DeliveryNoteStatus Status { get; set; }

        [MaxLength(500)]
        public string? Note { get; set; }

        [MaxLength(200)]
        public string? ReceivedBy { get; set; }
    }
}
