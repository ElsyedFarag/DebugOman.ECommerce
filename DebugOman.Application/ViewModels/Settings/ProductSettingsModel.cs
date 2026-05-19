namespace DebugOman.Application.ViewModels.Settings
{
    public class ProductSettingsModel
    {
        public int ProductsPerPage { get; set; }
        public bool EnableProductReviews { get; set; }
        public bool EnableWishlist { get; set; }
        public bool EnableCompareProducts { get; set; }
        public bool EnableLowStockNotification { get; set; }
        public int LowStockThreshold { get; set; }
    }
}
