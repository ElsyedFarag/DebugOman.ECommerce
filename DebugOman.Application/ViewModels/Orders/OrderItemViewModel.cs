using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Application.ViewModels.Orders
{
    public class OrderItemViewModel
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}