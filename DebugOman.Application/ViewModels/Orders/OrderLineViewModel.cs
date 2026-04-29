using DebugOman.Application.ViewModels.Products;

namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class OrderLineViewModel
    {
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string? ProductNameSnapshot { get; set; }
        public ProductViewModel? Product { get; set; }
    }
}