using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class CreateDiscountCreditNoteViewModel
    {
        [Required]
        public int QuotationId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal DiscountAmount { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}