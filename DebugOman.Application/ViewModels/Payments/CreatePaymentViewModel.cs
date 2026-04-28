using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Payments
{
    public class CreatePaymentViewModel
    {
        [Required(ErrorMessage = "Invoice is required")]
        [Display(Name = "Invoice")]
        public int InvoiceId { get; set; }

        [Required(ErrorMessage = "Payment method is required")]
        [Display(Name = "Payment Method")]
        public int PaymentMethodId { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.001, 999999.999, ErrorMessage = "Amount must be between 0.001 and 999,999.999 OMR")]
        [Display(Name = "Amount")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [Display(Name = "Reference Number")]
        [MaxLength(100, ErrorMessage = "Reference number cannot exceed 100 characters")]
        public string? ReferenceNumber { get; set; }

        [Display(Name = "Transaction ID")]
        [MaxLength(500, ErrorMessage = "Transaction ID cannot exceed 500 characters")]
        public string? TransactionId { get; set; }

        [Display(Name = "Notes")]
        [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }

        public string? InvoiceNumber { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal InvoiceTotalAmount { get; set; }
        public List<SelectListItem> Invoices { get; set; } = new();
        public List<SelectListItem> PaymentMethods { get; set; } = new();
    }
}