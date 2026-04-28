using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Payments
{
    public class ProcessRefundViewModel
    {
        public int PaymentId { get; set; }

        [Required(ErrorMessage = "Refund amount is required")]
        [Range(0.001, 999999.999, ErrorMessage = "Refund amount must be between 0.001 and 999,999.999 OMR")]
        [Display(Name = "Refund Amount")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Refund reason is required")]
        [Display(Name = "Refund Reason")]
        [MaxLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string Reason { get; set; } = string.Empty;

        public decimal OriginalAmount { get; set; }
        public decimal MaxRefundableAmount { get; set; }
        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string PaymentMethodName { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string? ReferenceNumber { get; set; }
    }
}