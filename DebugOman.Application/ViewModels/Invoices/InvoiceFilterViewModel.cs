using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Invoices
{
    public class InvoiceFilterViewModel
    {
        [Display(Name = "From Date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "To Date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        [Display(Name = "Status")]
        public InvoiceStatus? Status { get; set; }

        [Display(Name = "Customer")]
        public int? CustomerId { get; set; }

        [Display(Name = "Invoice Number")]
        public string? InvoiceNumber { get; set; }
    }
}