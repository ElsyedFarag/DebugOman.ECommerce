using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class EditOrderViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;

        public int? CustomerId { get; set; }
        public int? CashierId { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderSource Source { get; set; }
        public OrderStatus Status { get; set; }

        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal ShippingCost { get; set; }
        public string? Notes { get; set; }

        public List<EditOrderItemViewModel> OrderItems { get; set; } = new();

        // Dropdowns
        public List<SelectListItem> Customers { get; set; } = new();
        public List<SelectListItem> Cashiers { get; set; } = new();
        public List<SelectListItem> Products { get; set; } = new();
        public Dictionary<string, decimal> ProductPrices { get; set; } = new();
    }
}