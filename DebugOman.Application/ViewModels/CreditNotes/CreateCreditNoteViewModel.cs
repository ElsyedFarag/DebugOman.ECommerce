using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class CreateCreditNoteViewModel
    {
        [Required]
        public CreditNoteType CreditNoteType { get; set; } = CreditNoteType.Return;

        [Display(Name = "Quotation")]
        public int? QuotationId { get; set; }

        [Display(Name = "Delivery Note")]
        public int? DeliveryNoteId { get; set; }

        [Required]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Credit Note Date")]
        public DateTime CreditNoteDate { get; set; } = DateTime.UtcNow;

        [Range(0, 100)]
        [Display(Name = "Tax Rate (%)")]
        public decimal TaxRate { get; set; } = 15;

        [MaxLength(500)]
        [Display(Name = "Reason")]
        public string? Reason { get; set; }

        public List<CreateCreditNoteItemViewModel> Items { get; set; } = new();
    }
}