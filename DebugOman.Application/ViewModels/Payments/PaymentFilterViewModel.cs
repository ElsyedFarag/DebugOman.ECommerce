using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Payments
{
    public class PaymentFilterViewModel
    {
        [Display(Name = "From Date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "To Date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        [Display(Name = "Status")]
        public PaymentStatus? Status { get; set; }

        [Display(Name = "Payment Method")]
        public int? PaymentMethodId { get; set; }

        [Display(Name = "Invoice Number")]
        public string? InvoiceNumber { get; set; }

        [Display(Name = "Customer")]
        public int? CustomerId { get; set; }
    }
}