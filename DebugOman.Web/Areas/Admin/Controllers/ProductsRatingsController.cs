using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsRatingsController : ProductsBaseController
    {
        public ProductsRatingsController(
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
        public async Task<IActionResult> Ratings(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var ratings = await _ratingService.GetProductRatingsAsync(id);
            var statistics = await _ratingService.GetRatingStatisticsAsync(id);

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.Statistics = statistics;

            return View(ratings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRating(int ratingId, int productId)
        {
            var rating = await _ratingService.GetRatingByIdAsync(ratingId);
            await _ratingService.DeleteRatingAsync(ratingId);

            if (rating != null)
            {
                await _auditLogService.LogDeleteAsync(rating, GetCurrentUserId(), GetCurrentUserName(), "ProductRating", ratingId.ToString());
            }

            TempData["SuccessMessage"] = "Rating deleted successfully!";
            return RedirectToAction(nameof(Ratings), new { id = productId });
        }
    }
}