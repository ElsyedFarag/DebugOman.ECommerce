namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class EditOrderItemViewModel
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}