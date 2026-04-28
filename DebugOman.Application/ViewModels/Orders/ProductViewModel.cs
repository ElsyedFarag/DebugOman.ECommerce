namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class ProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Sku { get; set; }
    }
}