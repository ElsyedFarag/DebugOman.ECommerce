using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationItemViewModel
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductSku { get; set; }
        public string? ProductDescription { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; } = 1;

        [Range(0, double.MaxValue)]
        public decimal UnitPrice { get; set; }

        [Range(0, double.MaxValue)]
        public decimal DiscountPerUnit { get; set; }

        [Range(0, 100)]
        public decimal LineDiscountPercentage { get; set; }

        public string? Notes { get; set; }

        public decimal TotalPrice => (UnitPrice - DiscountPerUnit) * Quantity;
    }
}
