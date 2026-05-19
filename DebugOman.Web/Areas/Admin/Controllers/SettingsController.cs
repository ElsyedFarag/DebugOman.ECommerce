using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using DebugOman.Application.ViewModels.Settings;
using DebugOman.Domain.Entities;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ISettingsService _settingsService;
        private readonly ILogger<SettingsController> _logger;

        public SettingsController(ISettingsService settingsService, ILogger<SettingsController> logger)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ──────────────────────────────────────────────
        // INDEX
        // ──────────────────────────────────────────────

        public async Task<IActionResult> Index(string activeTab = "general")
        {
            var settings = await _settingsService.GetSettingsAsync();
            ViewBag.ActiveTab = activeTab;

            return View(settings);
        }

        // ──────────────────────────────────────────────
        // SECTION UPDATES  (POST endpoints)
        // ──────────────────────────────────────────────

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateGeneral([FromBody] UpdateGeneralSettingsModel model)
        {
            if (!ModelState.IsValid)
                return Task.FromResult(ValidationError());

            return ExecuteUpdateAsync(async settings =>
            {
                settings.SiteName = model.SiteName;
                settings.SiteEmail = model.SiteEmail;
                settings.SiteDescription = model.SiteDescription;
                settings.SiteLogo = model.SiteLogo;
                settings.SiteFavicon = model.SiteFavicon;
                settings.SitePhone = model.SitePhone;
                settings.SitePhone2 = model.SitePhone2;
                settings.SiteAddress = model.SiteAddress;
                settings.IsStoreEnabled = model.IsStoreEnabled;
            }, "General Settings", "Error updating general settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdatePayment([FromBody] PaymentSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.EnableCashOnDelivery = model.EnableCashOnDelivery;
                settings.EnableBankTransfer = model.EnableBankTransfer;
                settings.BankTransferDetails = model.BankTransferDetails;
                settings.EnableCreditCard = model.EnableCreditCard;
                settings.StripePublicKey = model.StripePublicKey;
                settings.StripeSecretKey = model.StripeSecretKey;
            }, "Payment Settings", "Error updating payment settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateShipping([FromBody] ShippingSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.EnableTax = model.EnableTax;
                settings.DefaultTaxRate = model.DefaultTaxRate;
                settings.TaxLabel = model.TaxLabel;
                settings.EnableFreeShipping = model.EnableFreeShipping;
                settings.FreeShippingMinimumAmount = model.FreeShippingMinimumAmount;
                settings.DefaultShippingCost = model.DefaultShippingCost;
                settings.EnableLocalPickup = model.EnableLocalPickup;
            }, "Shipping & Tax Settings", "Error updating shipping settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateProducts([FromBody] ProductSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.ProductsPerPage = model.ProductsPerPage;
                settings.EnableProductReviews = model.EnableProductReviews;
                settings.EnableWishlist = model.EnableWishlist;
                settings.EnableCompareProducts = model.EnableCompareProducts;
                settings.EnableLowStockNotification = model.EnableLowStockNotification;
                settings.LowStockThreshold = model.LowStockThreshold;
            }, "Product Settings", "Error updating product settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateOrders([FromBody] OrderSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.AllowGuestCheckout = model.AllowGuestCheckout;
                settings.RequireLoginForCheckout = model.RequireLoginForCheckout;
                settings.EnableOrderTracking = model.EnableOrderTracking;
                settings.AutoCancelOrderDays = model.AutoCancelOrderDays;
                settings.AutoCompleteOrderDays = model.AutoCompleteOrderDays;
            }, "Order Settings", "Error updating order settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateNotifications([FromBody] NotificationSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.SendOrderConfirmationEmail = model.SendOrderConfirmationEmail;
                settings.SendOrderStatusUpdateEmail = model.SendOrderStatusUpdateEmail;
                settings.SendAdminNewOrderNotification = model.SendAdminNewOrderNotification;
                settings.AdminNotificationEmails = model.AdminNotificationEmails;
                settings.SendLowStockNotification = model.SendLowStockNotification;
            }, "Notification Settings", "Error updating notification settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateSEO([FromBody] SEOSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.MetaTitle = model.MetaTitle;
                settings.MetaDescription = model.MetaDescription;
                settings.MetaKeywords = model.MetaKeywords;
                settings.GoogleAnalyticsId = model.GoogleAnalyticsId;
                settings.FacebookPixelId = model.FacebookPixelId;
            }, "SEO Settings", "Error updating SEO settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateMedia([FromBody] MediaSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.MaxImageSizeMB = model.MaxImageSizeMB;
                settings.AllowedImageExtensions = model.AllowedImageExtensions;
                settings.EnableCaching = model.EnableCaching;
                settings.CacheDurationMinutes = model.CacheDurationMinutes;
                settings.ThumbnailWidth = model.ThumbnailWidth;
                settings.ThumbnailHeight = model.ThumbnailHeight;
                settings.ProductImageWidth = model.ProductImageWidth;
                settings.ProductImageHeight = model.ProductImageHeight;
            }, "Media Settings", "Error updating media settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateSecurity([FromBody] SecuritySettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.EnableHttps = model.EnableHttps;
                settings.EnableRegistration = model.EnableRegistration;
                settings.RequireEmailConfirmation = model.RequireEmailConfirmation;
                settings.EnableSocialLogin = model.EnableSocialLogin;
                settings.FacebookAppId = model.FacebookAppId;
                settings.GoogleClientId = model.GoogleClientId;
            }, "Security Settings", "Error updating security settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateAppearance([FromBody] AppearanceSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.ThemeName = model.ThemeName;
                settings.PrimaryColor = model.PrimaryColor;
                settings.SecondaryColor = model.SecondaryColor;
                settings.EnableRTL = model.EnableRTL;
            }, "Appearance Settings", "Error updating appearance settings");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> UpdateMaintenance([FromBody] MaintenanceSettingsModel model)
        {
            return ExecuteUpdateAsync(async settings =>
            {
                settings.IsMaintenanceMode = model.IsMaintenanceMode;
                settings.MaintenanceMessage = model.MaintenanceMessage;
            }, "Maintenance Settings", "Error updating maintenance settings");
        }

        // ──────────────────────────────────────────────
        // SINGLE SETTING
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> GetSetting(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { success = false, message = "Setting name is required" });

            try
            {
                var value = await _settingsService.GetSettingValueAsync<object>(name);
                return Ok(new { name, value, success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting setting {SettingName}", name);
                return BadRequest(new { success = false, message = "Setting not found" });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSingleSetting([FromBody] SingleSettingModel model)
        {
            if (!ModelState.IsValid)
                return ValidationError();

            try
            {
                var success = await _settingsService.UpdateSettingAsync(model.Name, model.Value);

                return success
                    ? Ok(new { success = true, message = "Setting updated successfully" })
                    : BadRequest(new { success = false, message = "Setting not found or cannot be updated" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating single setting {SettingName}", model.Name);
                return ServerError("An error occurred while updating the setting");
            }
        }

        // ──────────────────────────────────────────────
        // RESET / EXPORT / IMPORT
        // ──────────────────────────────────────────────

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetSettings()
        {
            try
            {
                var success = await _settingsService.ResetToDefaultAsync();

                if (success)
                {
                    TempData["Success"] = "All settings have been reset to default";
                    return Ok(new { success = true, message = "Settings reset successfully" });
                }

                return BadRequest(new { success = false, message = "An error occurred while resetting settings" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting settings");
                return ServerError("An error occurred while resetting settings");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportSettings()
        {
            try
            {
                var json = await _settingsService.ExportSettingsAsJsonAsync();
                var bytes = System.Text.Encoding.UTF8.GetBytes(json);
                var fileName = $"settings_backup_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";

                return File(bytes, "application/json", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting settings");
                TempData["Error"] = "An error occurred while exporting settings";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportSettings(IFormFile file)
        {
            if (file is null || file.Length == 0)
            {
                TempData["Error"] = "Please select a valid file";
                return RedirectToAction(nameof(Index));
            }

            if (!Path.GetExtension(file.FileName).Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Please select a valid JSON file";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var reader = new StreamReader(file.OpenReadStream());
                var json = await reader.ReadToEndAsync();

                var success = await _settingsService.ImportSettingsFromJsonAsync(json);

                TempData[success ? "Success" : "Error"] = success
                    ? "Settings imported successfully"
                    : "An error occurred while importing settings. Please verify the backup file";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing settings");
                TempData["Error"] = "An error occurred while importing settings";
            }

            return RedirectToAction(nameof(Index));
        }

        // ──────────────────────────────────────────────
        // PRIVATE HELPERS
        // ──────────────────────────────────────────────

        /// <summary>
        /// Loads current settings, applies changes, saves them,
        /// and returns a JSON response.
        /// </summary>
        private async Task<IActionResult> ExecuteUpdateAsync(
            Func<SiteSettings, Task> applyChanges,
            string sectionName,
            string logMessage)
        {
            try
            {
                var settings = await _settingsService.GetSettingsAsync();

                await applyChanges(settings);

                await _settingsService.UpdateSettingsAsync(settings);

                return Ok(new
                {
                    success = true,
                    message = $"{sectionName} updated successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, logMessage);
                return ServerError("An error occurred while updating settings");
            }
        }

        private IActionResult ValidationError() =>
            BadRequest(new
            {
                success = false,
                errors = ModelState.Values.SelectMany(v => v.Errors)
            });

        private IActionResult ServerError(string message) =>
            StatusCode(StatusCodes.Status500InternalServerError,
                new { success = false, message });
    }
}