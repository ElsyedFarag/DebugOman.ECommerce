namespace DebugOman.Application.ViewModels.Settings
{
    public class UpdateGeneralSettingsModel
    {
        public string SiteName { get; set; }
        public string SiteEmail { get; set; }
        public string SiteDescription { get; set; }
        public string SiteLogo { get; set; }
        public string SiteFavicon { get; set; }
        public string SitePhone { get; set; }
        public string SitePhone2 { get; set; }
        public string SiteAddress { get; set; }
        public bool IsStoreEnabled { get; set; }
    }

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
        public bool EnableTax { get; set; }
        public decimal DefaultTaxRate { get; set; }
        public string TaxLabel { get; set; }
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

    public class MediaSettingsModel
    {
        public int MaxImageSizeMB { get; set; }
        public string AllowedImageExtensions { get; set; }
        public bool EnableCaching { get; set; }
        public int CacheDurationMinutes { get; set; }
        public int ThumbnailWidth { get; set; }
        public int ThumbnailHeight { get; set; }
        public int ProductImageWidth { get; set; }
        public int ProductImageHeight { get; set; }
    }

    public class SecuritySettingsModel
    {
        public bool EnableHttps { get; set; }
        public bool EnableRegistration { get; set; }
        public bool RequireEmailConfirmation { get; set; }
        public bool EnableSocialLogin { get; set; }
        public string FacebookAppId { get; set; }
        public string GoogleClientId { get; set; }
    }

    public class AppearanceSettingsModel
    {
        public string ThemeName { get; set; }
        public string PrimaryColor { get; set; }
        public string SecondaryColor { get; set; }
        public bool EnableRTL { get; set; }
    }

    public class MaintenanceSettingsModel
    {
        public bool IsMaintenanceMode { get; set; }
        public string MaintenanceMessage { get; set; }
    }

    public class SingleSettingModel
    {
        public string Name { get; set; }
        public object Value { get; set; }
    }
}
