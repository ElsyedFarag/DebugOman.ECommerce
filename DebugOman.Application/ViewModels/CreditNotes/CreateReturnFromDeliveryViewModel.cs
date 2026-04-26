using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class CreateReturnFromDeliveryViewModel
    {
        [Required]
        public int DeliveryNoteId { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        public List<CreateReturnItemViewModel> Items { get; set; } = new();
    }
}