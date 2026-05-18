using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebugOman.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NewMig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancellationPolicy",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "CodExtraFee",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "ContactAddress",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "DeliveryShippingCost",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "FacebookUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "FaviconUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "FooterLogoUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "FreeShippingThreshold",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "GoogleMapsUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "HeroBackgroundImage",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "HeroButtonLink",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "HeroButtonText",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "HeroSubtitle",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "HeroTitle",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "InstagramUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "InternationalShippingCost",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "LinkedInUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "LogoUrl",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "MaximumOrderAmount",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "MinimumOrderAmount",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "PrivacyPolicy",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "RefundPolicy",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "ReturnPolicy",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "ShippingPolicy",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "StorePickupAddress",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "TermsOfService",
                table: "SiteSettings");

            migrationBuilder.RenameColumn(
                name: "YouTubeUrl",
                table: "SiteSettings",
                newName: "SiteAddress");

            migrationBuilder.RenameColumn(
                name: "WhatsAppNumber",
                table: "SiteSettings",
                newName: "ThemeName");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "SiteSettings",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "TwitterUrl",
                table: "SiteSettings",
                newName: "MetaDescription");

            migrationBuilder.RenameColumn(
                name: "TikTokUrl",
                table: "SiteSettings",
                newName: "GoogleClientId");

            migrationBuilder.RenameColumn(
                name: "TaxRate",
                table: "SiteSettings",
                newName: "FreeShippingMinimumAmount");

            migrationBuilder.RenameColumn(
                name: "SnapchatUrl",
                table: "SiteSettings",
                newName: "FacebookAppId");

            migrationBuilder.RenameColumn(
                name: "SiteKeywords",
                table: "SiteSettings",
                newName: "BankTransferDetails");

            migrationBuilder.RenameColumn(
                name: "RequireAccountToCheckout",
                table: "SiteSettings",
                newName: "SendOrderStatusUpdateEmail");

            migrationBuilder.RenameColumn(
                name: "RelatedProductsLimit",
                table: "SiteSettings",
                newName: "ThumbnailWidth");

            migrationBuilder.RenameColumn(
                name: "PickupShippingCost",
                table: "SiteSettings",
                newName: "DefaultTaxRate");

            migrationBuilder.RenameColumn(
                name: "PickupEstimatedDays",
                table: "SiteSettings",
                newName: "ThumbnailHeight");

            migrationBuilder.RenameColumn(
                name: "NewArrivalsLimit",
                table: "SiteSettings",
                newName: "ProductImageWidth");

            migrationBuilder.RenameColumn(
                name: "MetaVerificationCode",
                table: "SiteSettings",
                newName: "AdminNotificationEmails");

            migrationBuilder.RenameColumn(
                name: "InternationalDeliveryDays",
                table: "SiteSettings",
                newName: "ProductImageHeight");

            migrationBuilder.RenameColumn(
                name: "GoogleTagManagerId",
                table: "SiteSettings",
                newName: "StripeSecretKey");

            migrationBuilder.RenameColumn(
                name: "FeaturedProductsLimit",
                table: "SiteSettings",
                newName: "MaxImageSizeMB");

            migrationBuilder.RenameColumn(
                name: "EstimatedDeliveryDays",
                table: "SiteSettings",
                newName: "LowStockThreshold");

            migrationBuilder.RenameColumn(
                name: "EnableReviews",
                table: "SiteSettings",
                newName: "SendOrderConfirmationEmail");

            migrationBuilder.RenameColumn(
                name: "EnableOnlinePayment",
                table: "SiteSettings",
                newName: "SendLowStockNotification");

            migrationBuilder.RenameColumn(
                name: "EnableInternationalShipping",
                table: "SiteSettings",
                newName: "SendAdminNewOrderNotification");

            migrationBuilder.RenameColumn(
                name: "EnableCompare",
                table: "SiteSettings",
                newName: "RequireLoginForCheckout");

            migrationBuilder.RenameColumn(
                name: "DeliveryEstimatedDays",
                table: "SiteSettings",
                newName: "DecimalPlaces");

            migrationBuilder.RenameColumn(
                name: "DefaultPaymentGateway",
                table: "SiteSettings",
                newName: "TaxLabel");

            migrationBuilder.RenameColumn(
                name: "ContactPhone",
                table: "SiteSettings",
                newName: "DefaultCurrency");

            migrationBuilder.RenameColumn(
                name: "ContactEmail",
                table: "SiteSettings",
                newName: "StripePublicKey");

            migrationBuilder.RenameColumn(
                name: "BestSellersLimit",
                table: "SiteSettings",
                newName: "CacheDurationMinutes");

            migrationBuilder.AlterColumn<string>(
                name: "UpdatedBy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MaintenanceMessage",
                table: "SiteSettings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "GoogleAnalyticsId",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "FacebookPixelId",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "AllowedImageExtensions",
                table: "SiteSettings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "AutoCancelOrderDays",
                table: "SiteSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "AutoCompleteOrderDays",
                table: "SiteSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CustomSettings",
                table: "SiteSettings",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DecimalSeparator",
                table: "SiteSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "EnableBankTransfer",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableCaching",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableCompareProducts",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableCreditCard",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableHttps",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableLocalPickup",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableLowStockNotification",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableOrderTracking",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableProductReviews",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableRTL",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableRegistration",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableSocialLogin",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnableTax",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStoreEnabled",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastUpdated",
                table: "SiteSettings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaKeywords",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MetaTitle",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PrimaryColor",
                table: "SiteSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "RequireEmailConfirmation",
                table: "SiteSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryColor",
                table: "SiteSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SiteEmail",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SiteFavicon",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SiteLogo",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SitePhone",
                table: "SiteSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SitePhone2",
                table: "SiteSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ThousandSeparator",
                table: "SiteSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowedImageExtensions",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "AutoCancelOrderDays",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "AutoCompleteOrderDays",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "CustomSettings",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "DecimalSeparator",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableBankTransfer",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableCaching",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableCompareProducts",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableCreditCard",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableHttps",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableLocalPickup",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableLowStockNotification",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableOrderTracking",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableProductReviews",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableRTL",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableRegistration",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableSocialLogin",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "EnableTax",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "IsStoreEnabled",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "LastUpdated",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "MetaKeywords",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "MetaTitle",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "PrimaryColor",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "RequireEmailConfirmation",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "SecondaryColor",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "SiteEmail",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "SiteFavicon",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "SiteLogo",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "SitePhone",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "SitePhone2",
                table: "SiteSettings");

            migrationBuilder.DropColumn(
                name: "ThousandSeparator",
                table: "SiteSettings");

            migrationBuilder.RenameColumn(
                name: "ThumbnailWidth",
                table: "SiteSettings",
                newName: "RelatedProductsLimit");

            migrationBuilder.RenameColumn(
                name: "ThumbnailHeight",
                table: "SiteSettings",
                newName: "PickupEstimatedDays");

            migrationBuilder.RenameColumn(
                name: "ThemeName",
                table: "SiteSettings",
                newName: "WhatsAppNumber");

            migrationBuilder.RenameColumn(
                name: "TaxLabel",
                table: "SiteSettings",
                newName: "DefaultPaymentGateway");

            migrationBuilder.RenameColumn(
                name: "StripeSecretKey",
                table: "SiteSettings",
                newName: "GoogleTagManagerId");

            migrationBuilder.RenameColumn(
                name: "StripePublicKey",
                table: "SiteSettings",
                newName: "ContactEmail");

            migrationBuilder.RenameColumn(
                name: "SiteAddress",
                table: "SiteSettings",
                newName: "YouTubeUrl");

            migrationBuilder.RenameColumn(
                name: "SendOrderStatusUpdateEmail",
                table: "SiteSettings",
                newName: "RequireAccountToCheckout");

            migrationBuilder.RenameColumn(
                name: "SendOrderConfirmationEmail",
                table: "SiteSettings",
                newName: "EnableReviews");

            migrationBuilder.RenameColumn(
                name: "SendLowStockNotification",
                table: "SiteSettings",
                newName: "EnableOnlinePayment");

            migrationBuilder.RenameColumn(
                name: "SendAdminNewOrderNotification",
                table: "SiteSettings",
                newName: "EnableInternationalShipping");

            migrationBuilder.RenameColumn(
                name: "RequireLoginForCheckout",
                table: "SiteSettings",
                newName: "EnableCompare");

            migrationBuilder.RenameColumn(
                name: "ProductImageWidth",
                table: "SiteSettings",
                newName: "NewArrivalsLimit");

            migrationBuilder.RenameColumn(
                name: "ProductImageHeight",
                table: "SiteSettings",
                newName: "InternationalDeliveryDays");

            migrationBuilder.RenameColumn(
                name: "MetaDescription",
                table: "SiteSettings",
                newName: "TwitterUrl");

            migrationBuilder.RenameColumn(
                name: "MaxImageSizeMB",
                table: "SiteSettings",
                newName: "FeaturedProductsLimit");

            migrationBuilder.RenameColumn(
                name: "LowStockThreshold",
                table: "SiteSettings",
                newName: "EstimatedDeliveryDays");

            migrationBuilder.RenameColumn(
                name: "GoogleClientId",
                table: "SiteSettings",
                newName: "TikTokUrl");

            migrationBuilder.RenameColumn(
                name: "FreeShippingMinimumAmount",
                table: "SiteSettings",
                newName: "TaxRate");

            migrationBuilder.RenameColumn(
                name: "FacebookAppId",
                table: "SiteSettings",
                newName: "SnapchatUrl");

            migrationBuilder.RenameColumn(
                name: "DefaultTaxRate",
                table: "SiteSettings",
                newName: "PickupShippingCost");

            migrationBuilder.RenameColumn(
                name: "DefaultCurrency",
                table: "SiteSettings",
                newName: "ContactPhone");

            migrationBuilder.RenameColumn(
                name: "DecimalPlaces",
                table: "SiteSettings",
                newName: "DeliveryEstimatedDays");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "SiteSettings",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CacheDurationMinutes",
                table: "SiteSettings",
                newName: "BestSellersLimit");

            migrationBuilder.RenameColumn(
                name: "BankTransferDetails",
                table: "SiteSettings",
                newName: "SiteKeywords");

            migrationBuilder.RenameColumn(
                name: "AdminNotificationEmails",
                table: "SiteSettings",
                newName: "MetaVerificationCode");

            migrationBuilder.AlterColumn<string>(
                name: "UpdatedBy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MaintenanceMessage",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000);

            migrationBuilder.AlterColumn<string>(
                name: "GoogleAnalyticsId",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "FacebookPixelId",
                table: "SiteSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<string>(
                name: "CancellationPolicy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "CodExtraFee",
                table: "SiteSettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ContactAddress",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "SiteSettings",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryShippingCost",
                table: "SiteSettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "FacebookUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FaviconUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterLogoUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "FreeShippingThreshold",
                table: "SiteSettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "GoogleMapsUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HeroBackgroundImage",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HeroButtonLink",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HeroButtonText",
                table: "SiteSettings",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HeroSubtitle",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HeroTitle",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InstagramUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "InternationalShippingCost",
                table: "SiteSettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "LinkedInUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LogoUrl",
                table: "SiteSettings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumOrderAmount",
                table: "SiteSettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumOrderAmount",
                table: "SiteSettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "PrivacyPolicy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RefundPolicy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReturnPolicy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ShippingPolicy",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "StorePickupAddress",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TermsOfService",
                table: "SiteSettings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
