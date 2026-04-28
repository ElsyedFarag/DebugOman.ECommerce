using DebugOman.Application.ViewModels.Payments;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Invoices
{
    public class InvoiceDetailsViewModel
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        public int? CashierId { get; set; }
        public int? OrderId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime? PaidAt { get; set; }
        public InvoiceStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }

        // Financial fields
        public decimal SubTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount => TotalAmount - PaidAmount;

        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public CustomerInfoViewModel? Customer { get; set; }
        public CashierInfoViewModel? Cashier { get; set; }
        public OrderInfoViewModel? Order { get; set; }

        // Collections
        public List<InvoiceItemDetailsViewModel> InvoiceItems { get; set; } = new();
        public List<PaymentDetailsViewModel> Payments { get; set; } = new();
    }
}