using DebugOman.Application.ViewModels.Payments;
using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Invoices
{

    public class CreateInvoiceViewModel
    {
        [Display(Name = "Customer")]
        public int? CustomerId { get; set; }

        [Display(Name = "Cashier")]
        public int? CashierId { get; set; }

        [Display(Name = "Order")]
        public int? OrderId { get; set; }

        [Display(Name = "Invoice Date")]
        [DataType(DataType.DateTime)]
        public DateTime InvoiceDate { get; set; } = DateTime.Now;

        public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        [Display(Name = "Discount")]
        [DataType(DataType.Currency)]
        public decimal Discount { get; set; }

        [Display(Name = "Tax")]
        [DataType(DataType.Currency)]
        public decimal Tax { get; set; }

        [Display(Name = "Shipping Cost")]
        [DataType(DataType.Currency)]
        public decimal ShippingCost { get; set; }

        [Display(Name = "Notes")]
        [DataType(DataType.MultilineText)]
        public string? Notes { get; set; }

        // Calculated fields
        public decimal SubTotal { get; set; }
        public decimal TotalAmount { get; set; }

        // Invoice Items
        public List<InvoiceItemViewModel> InvoiceItems { get; set; } = new();
    }
}