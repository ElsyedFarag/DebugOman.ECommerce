using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Invoices
{
    public class InvoiceItemViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Display(Name = "Product")]
        public string? ProductName { get; set; }

        [Display(Name = "Product Name Snapshot")]
        public string? ProductNameSnapshot { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; } = 1;

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Unit price must be greater than 0")]
        [DataType(DataType.Currency)]
        public decimal UnitPrice { get; set; }

        [DataType(DataType.Currency)]
        public decimal TotalPrice => Quantity * UnitPrice;

        public int TempId { get; set; }
    }
}