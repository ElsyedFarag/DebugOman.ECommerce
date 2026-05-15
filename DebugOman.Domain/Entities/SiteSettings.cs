namespace DebugOman.Domain.Entities
{
    public class SiteSettings
    {
        [Key]
        public int Id { get; set; }

        // ========== المعلومات الأساسية ==========
        [MaxLength(200)]
        public string SiteName { get; set; } = "Debug Oman";

        [MaxLength(500)]
        public string SiteDescription { get; set; } = "Your trusted source for IoT components and electronics in Oman";

        [MaxLength(500)]
        public string SiteKeywords { get; set; } = "IoT, Electronics, Arduino, Sensors, Oman";

        [MaxLength(500)]
        public string LogoUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string FaviconUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string FooterLogoUrl { get; set; } = string.Empty;

        // ========== معلومات التواصل ==========
        [MaxLength(200)]
        public string ContactEmail { get; set; } = "info@debugoman.com";

        [MaxLength(50)]
        public string ContactPhone { get; set; } = "+968 1234 5678";

        [MaxLength(50)]
        public string WhatsAppNumber { get; set; } = string.Empty;

        [MaxLength(500)]
        public string ContactAddress { get; set; } = "Muscat, Oman";

        [MaxLength(500)]
        public string GoogleMapsUrl { get; set; } = string.Empty;

        // ========== وسائل التواصل الاجتماعي ==========
        [MaxLength(500)]
        public string FacebookUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string InstagramUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string TwitterUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string LinkedInUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string YouTubeUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string TikTokUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        public string SnapchatUrl { get; set; } = string.Empty;

        // ========== إعدادات المتجر ==========
        [Column(TypeName = "decimal(18,2)")]
        public decimal FreeShippingThreshold { get; set; } = 25;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxRate { get; set; } = 5;

        [MaxLength(10)]
        public string CurrencyCode { get; set; } = "OMR";

        [MaxLength(10)]
        public string CurrencySymbol { get; set; } = "OMR";

        [Column(TypeName = "decimal(18,2)")]
        public decimal DefaultShippingCost { get; set; } = 5;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinimumOrderAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MaximumOrderAmount { get; set; } = 10000;

        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryShippingCost { get; set; } = 3;

        [Column(TypeName = "decimal(18,2)")]
        public decimal PickupShippingCost { get; set; } = 0;

        public int DeliveryEstimatedDays { get; set; } = 2;
        public int PickupEstimatedDays { get; set; } = 1;

        public string StorePickupAddress { get; set; } = string.Empty;

        // ========== إعدادات المنتجات ==========
        public int ProductsPerPage { get; set; } = 20;
        public int RelatedProductsLimit { get; set; } = 4;
        public int FeaturedProductsLimit { get; set; } = 8;
        public int BestSellersLimit { get; set; } = 8;
        public int NewArrivalsLimit { get; set; } = 8;

        // ========== إعدادات الميزات ==========
        public bool EnableReviews { get; set; } = true;
        public bool EnableWishlist { get; set; } = true;
        public bool EnableCompare { get; set; } = false;
        public bool AllowGuestCheckout { get; set; } = true;
        public bool RequireAccountToCheckout { get; set; } = false;

        // ========== إعدادات الدفع ==========
        [MaxLength(50)]
        public string DefaultPaymentGateway { get; set; } = "Thawani";
        public bool EnableCashOnDelivery { get; set; } = true;
        public bool EnableOnlinePayment { get; set; } = true;
        [Column(TypeName = "decimal(18,2)")]
        public decimal CodExtraFee { get; set; } = 0;

        // ========== إعدادات الشحن ==========
        public bool EnableFreeShipping { get; set; } = true;
        public bool EnableInternationalShipping { get; set; } = false;
        [Column(TypeName = "decimal(18,2)")]
        public decimal InternationalShippingCost { get; set; } = 25;
        public int EstimatedDeliveryDays { get; set; } = 3;
        public int InternationalDeliveryDays { get; set; } = 14;

        // ========== السياسات ==========
        [Column(TypeName = "nvarchar(max)")]
        public string PrivacyPolicy { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(max)")]
        public string TermsOfService { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(max)")]
        public string ShippingPolicy { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(max)")]
        public string ReturnPolicy { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(max)")]
        public string RefundPolicy { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(max)")]
        public string CancellationPolicy { get; set; } = string.Empty;

        // ========== إعدادات SEO والتحليلات ==========
        [MaxLength(200)]
        public string GoogleAnalyticsId { get; set; } = string.Empty;

        [MaxLength(200)]
        public string FacebookPixelId { get; set; } = string.Empty;

        [MaxLength(200)]
        public string GoogleTagManagerId { get; set; } = string.Empty;

        [MaxLength(500)]
        public string MetaVerificationCode { get; set; } = string.Empty;

        // ========== النصوص الترويجية ==========
        [Column(TypeName = "nvarchar(max)")]
        public string HeroTitle { get; set; } = "Welcome to Debug Oman";

        [Column(TypeName = "nvarchar(max)")]
        public string HeroSubtitle { get; set; } = "Your trusted source for IoT components and electronics";

        [MaxLength(100)]
        public string HeroButtonText { get; set; } = "Shop Now";

        [MaxLength(500)]
        public string HeroButtonLink { get; set; } = "/products";

        [MaxLength(500)]
        public string HeroBackgroundImage { get; set; } = string.Empty;

        // ========== وضع الصيانة ==========
        public bool IsMaintenanceMode { get; set; } = false;

        [Column(TypeName = "nvarchar(max)")]
        public string MaintenanceMessage { get; set; } = "We are currently under maintenance. Please check back soon!";

        // ========== معلومات التحديث ==========
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public string? UpdatedBy { get; set; }
    }
}