using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsBulkController : ProductsBaseController
    {
        public ProductsBulkController(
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(int[] productIds)
        {
            if (productIds != null && productIds.Length > 0)
            {
                await _auditLogService.LogAsync(GetCurrentUserId(), GetCurrentUserName(), "BulkDelete", "Product", string.Join(",", productIds),
                    $"Bulk deleting {productIds.Length} products", null, null, "Products", "BulkDelete", true, null);

                await _productCoreService.BulkDeleteAsync(productIds);
                TempData["SuccessMessage"] = $"{productIds.Length} products deleted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No products selected for deletion.";
            }

            return RedirectToAction("Index", "ProductsCRUD");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(int[] productIds, bool isActive)
        {
            if (productIds != null && productIds.Length > 0)
            {
                await _productCoreService.BulkUpdateStatusAsync(productIds, isActive);
                TempData["SuccessMessage"] = $"{productIds.Length} products updated successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No products selected for update.";
            }

            return RedirectToAction("Index", "ProductsCRUD");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateFeatured(int[] productIds, bool isFeatured)
        {
            if (productIds != null && productIds.Length > 0)
            {
                await _productCoreService.BulkUpdateFeaturedAsync(productIds, isFeatured);
                TempData["SuccessMessage"] = $"{productIds.Length} products updated successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No products selected for update.";
            }

            return RedirectToAction("Index", "ProductsCRUD");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateCategory(int[] productIds, int categoryId)
        {
            if (productIds != null && productIds.Length > 0)
            {
                await _productCoreService.BulkUpdateCategoryAsync(productIds, categoryId);
                TempData["SuccessMessage"] = $"{productIds.Length} products updated successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No products selected for update.";
            }

            return RedirectToAction("Index", "ProductsCRUD");
        }
    }
}