using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using DebugOman.Application.ViewModels.Settings;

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
            _settingsService = settingsService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var settings = _settingsService.GetSettings();
            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateGeneral([FromBody] SiteSettings settings)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _settingsService.UpdateSettingsAsync(settings);
                TempData["Success"] = "تم تحديث الإعدادات العامة بنجاح";
                return Ok(new { success = true, message = "تم التحديث بنجاح" });
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحديث الإعدادات العامة");
                return StatusCode(500, new { success = false, message = "حدث خطأ أثناء التحديث" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePayment([FromBody] PaymentSettingsModel paymentSettings)
        {
            var settings = _settingsService.GetSettings();

            settings.EnableCashOnDelivery = paymentSettings.EnableCashOnDelivery;
            settings.EnableBankTransfer = paymentSettings.EnableBankTransfer;
            settings.BankTransferDetails = paymentSettings.BankTransferDetails;
            settings.EnableCreditCard = paymentSettings.EnableCreditCard;
            settings.StripePublicKey = paymentSettings.StripePublicKey;
            settings.StripeSecretKey = paymentSettings.StripeSecretKey;

            await _settingsService.UpdateSettingsAsync(settings);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateShipping([FromBody] ShippingSettingsModel shippingSettings)
        {
            var settings = _settingsService.GetSettings();

            settings.EnableFreeShipping = shippingSettings.EnableFreeShipping;
            settings.FreeShippingMinimumAmount = shippingSettings.FreeShippingMinimumAmount;
            settings.DefaultShippingCost = shippingSettings.DefaultShippingCost;
            settings.EnableLocalPickup = shippingSettings.EnableLocalPickup;

            await _settingsService.UpdateSettingsAsync(settings);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProducts([FromBody] ProductSettingsModel productSettings)
        {
            var settings = _settingsService.GetSettings();

            settings.ProductsPerPage = productSettings.ProductsPerPage;
            settings.EnableProductReviews = productSettings.EnableProductReviews;
            settings.EnableWishlist = productSettings.EnableWishlist;
            settings.EnableCompareProducts = productSettings.EnableCompareProducts;
            settings.EnableLowStockNotification = productSettings.EnableLowStockNotification;
            settings.LowStockThreshold = productSettings.LowStockThreshold;

            await _settingsService.UpdateSettingsAsync(settings);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrders([FromBody] OrderSettingsModel orderSettings)
        {
            var settings = _settingsService.GetSettings();

            settings.AllowGuestCheckout = orderSettings.AllowGuestCheckout;
            settings.RequireLoginForCheckout = orderSettings.RequireLoginForCheckout;
            settings.EnableOrderTracking = orderSettings.EnableOrderTracking;
            settings.AutoCancelOrderDays = orderSettings.AutoCancelOrderDays;
            settings.AutoCompleteOrderDays = orderSettings.AutoCompleteOrderDays;

            await _settingsService.UpdateSettingsAsync(settings);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateNotifications([FromBody] NotificationSettingsModel notificationSettings)
        {
            var settings =  _settingsService.GetSettings();

            settings.SendOrderConfirmationEmail = notificationSettings.SendOrderConfirmationEmail;
            settings.SendOrderStatusUpdateEmail = notificationSettings.SendOrderStatusUpdateEmail;
            settings.SendAdminNewOrderNotification = notificationSettings.SendAdminNewOrderNotification;
            settings.AdminNotificationEmails = notificationSettings.AdminNotificationEmails;
            settings.SendLowStockNotification = notificationSettings.SendLowStockNotification;

            await _settingsService.UpdateSettingsAsync(settings);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSEO([FromBody] SEOSettingsModel seoSettings)
        {
            var settings =  _settingsService.GetSettings();

            settings.MetaTitle = seoSettings.MetaTitle;
            settings.MetaDescription = seoSettings.MetaDescription;
            settings.MetaKeywords = seoSettings.MetaKeywords;
            settings.GoogleAnalyticsId = seoSettings.GoogleAnalyticsId;
            settings.FacebookPixelId = seoSettings.FacebookPixelId;

            await _settingsService.UpdateSettingsAsync(settings);
            return Ok(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> ResetSettings()
        {
            await _settingsService.ResetToDefaultAsync();
            TempData["Success"] = "تم إعادة تعيين جميع الإعدادات إلى الوضع الافتراضي";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ExportSettings()
        {
            var json = await _settingsService.ExportSettingsAsJsonAsync();
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            return File(bytes, "application/json", $"settings_backup_{System.DateTime.Now:yyyyMMdd_HHmmss}.json");
        }

        [HttpPost]
        public async Task<IActionResult> ImportSettings(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "الرجاء اختيار ملف صالح";
                return RedirectToAction(nameof(Index));
            }

            using var reader = new System.IO.StreamReader(file.OpenReadStream());
            var json = await reader.ReadToEndAsync();

            var success = await _settingsService.ImportSettingsFromJsonAsync(json);

            if (success)
            {
                TempData["Success"] = "تم استيراد الإعدادات بنجاح";
            }
            else
            {
                TempData["Error"] = "حدث خطأ أثناء استيراد الإعدادات";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetSetting(string name)
        {
            var value = await _settingsService.GetSettingValueAsync<object>(name);
            return Ok(new { name, value });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSingleSetting([FromBody] SingleSettingModel model)
        {
            var success = await _settingsService.UpdateSettingAsync(model.Name, model.Value);

            if (success)
            {
                return Ok(new { success = true, message = "تم تحديث الإعداد بنجاح" });
            }

            return BadRequest(new { success = false, message = "لم يتم العثور على الإعداد" });
        }
    }

    
}