using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsPricingController : ProductsBaseController
    {
        public ProductsPricingController(
    IProductCoreService productCoreService,
            IInventoryService inventoryService,
            IProductImageService imageService,
            IProductRatingService ratingService,
            IProductVariantService variantService,
            IProductTagService tagService,
            IProductFeatureService featureService,
            IProductPricingService pricingService,
            IProductSupplierService productSupplierService,
            ICategoryService categoryService,
            IBrandService brandService,
            ISupplierService supplierService,
            IAuditLogService auditLogService,
            IMapper mapper,
            IWebHostEnvironment webHostEnvironment,
            ILogger<ProductsBaseController> logger)
            : base(productCoreService, inventoryService, imageService, ratingService,
                  variantService, tagService, pricingService, productSupplierService,
                  categoryService, brandService, supplierService, auditLogService,
                  mapper, webHostEnvironment, logger, featureService)
        {
        }
        [HttpGet]
        public async Task<IActionResult> PriceHistory(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var priceHistory = await _pricingService.GetPriceHistoryAsync(id);

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.CurrentPrice = product.Price;
            ViewBag.DiscountedPrice = product.HasActiveDiscount ? product.DiscountedPrice : product.Price;

            return View(priceHistory);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyDiscount(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate)
        {
            if (discountPercentage < 0 || discountPercentage > 100)
            {
                TempData["ErrorMessage"] = "Discount percentage must be between 0 and 100.";
                return RedirectToAction(nameof(PriceHistory), new { id = productId });
            }

            var start = startDate ?? DateTime.UtcNow;
            var end = endDate ?? start.AddDays(30);

            var oldProduct = await _productCoreService.GetByIdAsync(productId);
            await _pricingService.ApplyDiscountAsync(productId, discountPercentage, start, end);

            TempData["SuccessMessage"] = $"Discount of {discountPercentage}% applied successfully!";
            return RedirectToAction(nameof(PriceHistory), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveDiscount(int productId)
        {
            await _pricingService.RemoveDiscountAsync(productId);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePrice(int productId, decimal newPrice, string? reason = null)
        {
            if (newPrice < 0)
                return Json(new { success = false, error = "Price cannot be negative." });

            var oldProduct = await _productCoreService.GetByIdAsync(productId);
            await _pricingService.UpdatePriceAsync(productId, newPrice, reason);
            var newProduct = await _productCoreService.GetByIdAsync(productId);

            await _auditLogService.LogUpdateAsync(oldProduct, newProduct, GetCurrentUserId(), GetCurrentUserName(), "Product", productId.ToString());

            var discountedPrice = newProduct?.DiscountedPrice ?? newPrice;

            return Json(new { success = true, newPrice, discountedPrice });
        }

        [HttpPost]
        public async Task<IActionResult> ExportPriceHistory(int productId)
        {
            var priceHistory = await _pricingService.GetPriceHistoryAsync(productId);
            var product = await _productCoreService.GetByIdAsync(productId);

            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction(nameof(PriceHistory), new { id = productId });
            }

            await _auditLogService.LogExportAsync(GetCurrentUserId(), GetCurrentUserName(), "PriceHistory", "CSV");

            var csv = new StringBuilder();
            csv.AppendLine("Date,Old Price,New Price,Change,Change %,Reason");

            foreach (var history in priceHistory.OrderByDescending(h => h.ChangedAt))
            {
                var change = history.NewPrice - history.OldPrice;
                var changePercent = history.OldPrice > 0 ? (change / history.OldPrice) * 100 : 0;
                csv.AppendLine($"\"{history.ChangedAt:yyyy-MM-dd HH:mm:ss}\",{history.OldPrice},{history.NewPrice},{change},{changePercent:F2},\"{history.ChangeReason?.Replace("\"", "\"\"") ?? ""}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = $"PriceHistory_{product.Name}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(bytes, "text/csv", fileName);
        }
    }
}