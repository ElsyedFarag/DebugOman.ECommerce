namespace DebugOman.Application.ViewModels.Settings
{
    // Models للبيانات
    public class PaymentSettingsModel
    {
        public bool EnableCashOnDelivery { get; set; }
        public bool EnableBankTransfer { get; set; }
        public string BankTransferDetails { get; set; }
        public bool EnableCreditCard { get; set; }
        public string StripePublicKey { get; set; }
        public string StripeSecretKey { get; set; }
    }

    public class ShippingSettingsModel
    {
        public bool EnableFreeShipping { get; set; }
        public decimal FreeShippingMinimumAmount { get; set; }
        public decimal DefaultShippingCost { get; set; }
        public bool EnableLocalPickup { get; set; }
    }

    public class ProductSettingsModel
    {
        public int ProductsPerPage { get; set; }
        public bool EnableProductReviews { get; set; }
        public bool EnableWishlist { get; set; }
        public bool EnableCompareProducts { get; set; }
        public bool EnableLowStockNotification { get; set; }
        public int LowStockThreshold { get; set; }
    }

    public class OrderSettingsModel
    {
        public bool AllowGuestCheckout { get; set; }
        public bool RequireLoginForCheckout { get; set; }
        public bool EnableOrderTracking { get; set; }
        public int AutoCancelOrderDays { get; set; }
        public int AutoCompleteOrderDays { get; set; }
    }

    public class NotificationSettingsModel
    {
        public bool SendOrderConfirmationEmail { get; set; }
        public bool SendOrderStatusUpdateEmail { get; set; }
        public bool SendAdminNewOrderNotification { get; set; }
        public string AdminNotificationEmails { get; set; }
        public bool SendLowStockNotification { get; set; }
    }

    public class SEOSettingsModel
    {
        public string MetaTitle { get; set; }
        public string MetaDescription { get; set; }
        public string MetaKeywords { get; set; }
        public string GoogleAnalyticsId { get; set; }
        public string FacebookPixelId { get; set; }
    }

    public class SingleSettingModel
    {
        public string Name { get; set; }
        public object Value { get; set; }
    }
}
