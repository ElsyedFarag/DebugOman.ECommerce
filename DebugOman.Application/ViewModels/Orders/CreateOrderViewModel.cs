using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class CreateOrderViewModel
    {
        // Order Information
        [Required]
        public OrderSource Source { get; set; } = OrderSource.POS;

        public int? CustomerId { get; set; }

        [Required(ErrorMessage = "Cashier is required")]
        public int? CashierId { get; set; }

        [Required]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        // Financial Fields
        [Range(0, double.MaxValue)]
        public decimal Discount { get; set; } = 0;

        [Range(0, double.MaxValue)]
        public decimal ShippingCost { get; set; } = 0;

        [Range(0, double.MaxValue)]
        public decimal Tax { get; set; } = 0;

        [Range(0, double.MaxValue)]
        public decimal SubTotal { get; set; } = 0;

        [Range(0, double.MaxValue)]
        public decimal TotalAmount { get; set; } = 0;

        public string? Notes { get; set; }

        // Order Items
        public List<OrderItemViewModel> OrderItems { get; set; } = new List<OrderItemViewModel>();

        // Dropdown Lists
        public List<SelectListItem> Customers { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Products { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Cashiers { get; set; } = new List<SelectListItem>();
    }
}