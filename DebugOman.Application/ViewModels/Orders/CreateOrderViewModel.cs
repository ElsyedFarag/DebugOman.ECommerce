using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class CreateOrderViewModel
    {
        public int? CustomerId { get; set; }
        public int? CashierId { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderSource Source { get; set; }
        public OrderStatus Status { get; set; }
        public decimal Discount { get; set; } = 0;
        public decimal Tax { get; set; } = 0;
        public decimal ShippingCost { get; set; } = 0;
        public string? Notes { get; set; }

        public List<OrderItemViewModel> OrderItems { get; set; } = new();

        // Dropdowns
        public List<SelectListItem> Customers { get; set; } = new();
        public List<SelectListItem> Cashiers { get; set; } = new();
        public List<SelectListItem> Products { get; set; } = new();
        public Dictionary<string, decimal> ProductPrices { get; set; } = new();
    }

    
}