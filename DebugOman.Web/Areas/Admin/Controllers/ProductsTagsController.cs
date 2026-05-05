using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsTagsController : ProductsBaseController
    {
        public ProductsTagsController(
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
        public async Task<IActionResult> Tags(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var tags = await _tagService.GetByProductIdAsync(id);
            var popularTags = await _tagService.GetPopularTagsAsync(10);

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.Tags = tags;
            ViewBag.PopularTags = popularTags;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTag(int productId, string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                TempData["ErrorMessage"] = "Tag cannot be empty.";
                return RedirectToAction(nameof(Tags), new { id = productId });
            }

            var result = await _tagService.AddTagAsync(productId, tag);
            TempData["SuccessMessage"] = "Tag added successfully!";
            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTagsBulk(int productId, string tags)
        {
            if (string.IsNullOrWhiteSpace(tags))
            {
                TempData["ErrorMessage"] = "Please enter at least one tag.";
                return RedirectToAction(nameof(Tags), new { id = productId });
            }

            var tagList = tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                               .Select(t => t.Trim())
                               .Where(t => !string.IsNullOrWhiteSpace(t))
                               .ToList();

            var result = await _tagService.AddTagsBulkAsync(productId, tagList);
            TempData["SuccessMessage"] = $"Added {tagList.Count} tags successfully!";
            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveTag(int productId, string tag)
        {
            var result = await _tagService.RemoveTagAsync(productId, tag);
            TempData["SuccessMessage"] = "Tag removed successfully!";
            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearAllTags(int productId)
        {
            var count = await _tagService.RemoveAllTagsAsync(productId);
            TempData["SuccessMessage"] = $"{count} tags removed successfully!";
            return RedirectToAction(nameof(Tags), new { id = productId });
        }
    }
}