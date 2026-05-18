using System.Text.Json;

namespace DebugOman.Domain.Entities
{
    public class SiteSettings
    {
        public int Id { get; set; }
        // إعدادات عامة
        [MaxLength(200)]
        public string SiteName { get; set; }

        [MaxLength(500)]
        public string SiteDescription { get; set; }

        [MaxLength(200)]
        public string SiteLogo { get; set; }

        [MaxLength(200)]
        public string SiteFavicon { get; set; }

        [MaxLength(200)]
        public string SiteEmail { get; set; }

        [MaxLength(20)]
        public string SitePhone { get; set; }

        [MaxLength(20)]
        public string SitePhone2 { get; set; }

        [MaxLength(500)]
        public string SiteAddress { get; set; }

        // إعدادات المتجر
        public bool IsStoreEnabled { get; set; } = true;

        [MaxLength(50)]
        public string DefaultCurrency { get; set; } = "OMR";

        [MaxLength(10)]
        public string CurrencySymbol { get; set; } = "ر.ع";

        public int DecimalPlaces { get; set; } = 2;

        [MaxLength(20)]
        public string ThousandSeparator { get; set; } = ",";

        [MaxLength(20)]
        public string DecimalSeparator { get; set; } = ".";

        // إعدادات الضرائب
        public bool EnableTax { get; set; } = true;

        [Range(0, 100)]
        public decimal DefaultTaxRate { get; set; } = 15;

        [MaxLength(50)]
        public string TaxLabel { get; set; } = "VAT";

        // إعدادات الشحن
        public bool EnableFreeShipping { get; set; } = false;

        [Range(0, 10000)]
        public decimal FreeShippingMinimumAmount { get; set; } = 200;

        public decimal DefaultShippingCost { get; set; } = 20;

        public bool EnableLocalPickup { get; set; } = true;

        // إعدادات الدفع
        public bool EnableCashOnDelivery { get; set; } = true;

        public bool EnableBankTransfer { get; set; } = true;

        [MaxLength(500)]
        public string BankTransferDetails { get; set; }

        public bool EnableCreditCard { get; set; } = true;

        [MaxLength(200)]
        public string StripePublicKey { get; set; }

        [MaxLength(200)]
        public string StripeSecretKey { get; set; }

        // إعدادات المنتجات
        public int ProductsPerPage { get; set; } = 12;

        public bool EnableProductReviews { get; set; } = true;

        public bool EnableWishlist { get; set; } = true;

        public bool EnableCompareProducts { get; set; } = true;

        public bool EnableLowStockNotification { get; set; } = true;

        public int LowStockThreshold { get; set; } = 5;

        // إعدادات الطلبات
        public bool AllowGuestCheckout { get; set; } = true;

        public bool RequireLoginForCheckout { get; set; } = false;

        public bool EnableOrderTracking { get; set; } = true;

        public int AutoCancelOrderDays { get; set; } = 7;

        public int AutoCompleteOrderDays { get; set; } = 14;

        // إعدادات الإشعارات
        public bool SendOrderConfirmationEmail { get; set; } = true;

        public bool SendOrderStatusUpdateEmail { get; set; } = true;

        public bool SendAdminNewOrderNotification { get; set; } = true;

        [MaxLength(500)]
        public string AdminNotificationEmails { get; set; }

        public bool SendLowStockNotification { get; set; } = true;

        // إعدادات SEO
        [MaxLength(200)]
        public string MetaTitle { get; set; }

        [MaxLength(500)]
        public string MetaDescription { get; set; }

        [MaxLength(200)]
        public string MetaKeywords { get; set; }

        [MaxLength(500)]
        public string GoogleAnalyticsId { get; set; }

        [MaxLength(500)]
        public string FacebookPixelId { get; set; }

        // إعدادات الصيانة
        public bool IsMaintenanceMode { get; set; } = false;

        [MaxLength(1000)]
        public string MaintenanceMessage { get; set; }

        public bool EnableHttps { get; set; } = true;

        // إعدادات الوسائط
        [Range(1, 20)]
        public int MaxImageSizeMB { get; set; } = 5;

        [MaxLength(50)]
        public string AllowedImageExtensions { get; set; } = ".jpg,.jpeg,.png,.gif,.webp";

        public int ThumbnailWidth { get; set; } = 300;

        public int ThumbnailHeight { get; set; } = 300;

        public int ProductImageWidth { get; set; } = 800;

        public int ProductImageHeight { get; set; } = 800;

        // إعدادات التخزين المؤقت
        public bool EnableCaching { get; set; } = true;

        public int CacheDurationMinutes { get; set; } = 60;

        // إعدادات الإجراءات
        public bool EnableRegistration { get; set; } = true;

        public bool RequireEmailConfirmation { get; set; } = true;

        public bool EnableSocialLogin { get; set; } = true;

        [MaxLength(500)]
        public string FacebookAppId { get; set; }

        [MaxLength(500)]
        public string GoogleClientId { get; set; }

        // إعدادات المظهر
        [MaxLength(50)]
        public string ThemeName { get; set; } = "Default";

        [MaxLength(20)]
        public string PrimaryColor { get; set; } = "#007bff";

        [MaxLength(20)]
        public string SecondaryColor { get; set; } = "#6c757d";

        public bool EnableRTL { get; set; } = true;

        // JSON للتخزين الديناميكي
        [MaxLength(4000)]
        public string CustomSettings { get; set; }

        // التواريخ
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastUpdated { get; set; }

        public string UpdatedBy { get; set; }

        // Method to get custom settings as dictionary
        public Dictionary<string, object> GetCustomSettings()
        {
            if (string.IsNullOrEmpty(CustomSettings))
                return new Dictionary<string, object>();

            return JsonSerializer.Deserialize<Dictionary<string, object>>(CustomSettings);
        }

        // Method to set custom settings
        public void SetCustomSettings(Dictionary<string, object> settings)
        {
            CustomSettings = JsonSerializer.Serialize(settings);
        }
    }
}