using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class CreateCreditNoteItemViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal UnitPrice { get; set; }

        [MaxLength(500)]
        public string? ReturnReason { get; set; }

        public int? QuotationItemId { get; set; }
        public int? DeliveryNoteItemId { get; set; }
    }
}