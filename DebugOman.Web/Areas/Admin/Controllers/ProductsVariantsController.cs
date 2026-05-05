using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsVariantsController : ProductsBaseController
    {
        public ProductsVariantsController(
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
        public async Task<IActionResult> Variants(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var variants = await _variantService.GetByProductIdAsync(id);

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.BasePrice = product.Price;
            ViewBag.HasVariants = variants.Any();

            return View(variants);
        }

        [HttpGet]
        public async Task<IActionResult> AddVariant(int productId)
        {
            var product = await _productCoreService.GetByIdAsync(productId);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = productId;
            ViewBag.BasePrice = product.Price;

            var model = new CreateVariantViewModel
            {
                ProductId = productId,
                Quantity = 0,
                PriceAdjustment = 0
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVariant(CreateVariantViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var product = await _productCoreService.GetByIdAsync(model.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.ProductId = model.ProductId;
                ViewBag.BasePrice = product?.Price ?? 0;
                return View(model);
            }

            var newVariant = await _variantService.AddAsync(model);
            await _auditLogService.LogCreateAsync(newVariant, GetCurrentUserId(), GetCurrentUserName(), "ProductVariant", newVariant.Id.ToString());

            TempData["SuccessMessage"] = "Variant added successfully!";
            return RedirectToAction(nameof(Variants), new { id = model.ProductId });
        }

        [HttpGet]
        public async Task<IActionResult> EditVariant(int id)
        {
            var variant = await _variantService.GetByIdAsync(id);
            if (variant == null)
            {
                TempData["ErrorMessage"] = "Variant not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var product = await _productCoreService.GetByIdAsync(variant.ProductId);
            ViewBag.ProductName = product?.Name;
            ViewBag.BasePrice = product?.Price ?? 0;

            var model = new CreateVariantViewModel
            {
                ProductId = variant.ProductId,
                Sku = variant.Sku,
                VariantName = variant.VariantName,
                Attributes = variant.Attributes,
                PriceAdjustment = variant.PriceAdjustment,
                Quantity = variant.Quantity,
                ImageUrl = variant.ImageUrl
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVariant(int id, CreateVariantViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var product = await _productCoreService.GetByIdAsync(model.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.BasePrice = product?.Price ?? 0;
                return View(model);
            }

            var oldVariant = await _variantService.GetByIdAsync(id);
            var variant = new ProductVariant
            {
                Id = id,
                ProductId = model.ProductId,
                Sku = model.Sku,
                VariantName = model.VariantName,
                AttributesJson = model.Attributes != null ? JsonSerializer.Serialize(model.Attributes) : null,
                PriceAdjustment = model.PriceAdjustment,
                Quantity = model.Quantity,
                ImageUrl = model.ImageUrl
            };

            await _variantService.UpdateAsync(variant);
            var newVariant = await _variantService.GetByIdAsync(id);

            await _auditLogService.LogUpdateAsync(oldVariant, newVariant, GetCurrentUserId(), GetCurrentUserName(), "ProductVariant", id.ToString());

            TempData["SuccessMessage"] = "Variant updated successfully!";
            return RedirectToAction(nameof(Variants), new { id = model.ProductId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVariant(int id, int productId)
        {
            var variant = await _variantService.GetByIdAsync(id);
            if (variant != null)
            {
                await _auditLogService.LogDeleteAsync(variant, GetCurrentUserId(), GetCurrentUserName(), "ProductVariant", id.ToString());
            }

            await _variantService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Variant deleted successfully!";
            return RedirectToAction(nameof(Variants), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> UploadVariantImage(IFormFile image)
        {
            if (image == null || image.Length == 0)
                return Json(new { success = false, error = "No image selected" });

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var fileExtension = Path.GetExtension(image.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(fileExtension))
                return Json(new { success = false, error = "Invalid file type" });

            if (image.Length > 5 * 1024 * 1024)
                return Json(new { success = false, error = "File size cannot exceed 5MB" });

            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "variants");
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            await using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(fileStream);
            }

            var imageUrl = $"/uploads/variants/{uniqueFileName}";
            return Json(new { success = true, imageUrl });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateVariantStock(int variantId, int quantity)
        {
            var result = await _variantService.UpdateStockAsync(variantId, quantity);
            return Json(new { success = result });
        }

        [HttpGet]
        public async Task<IActionResult> CheckVariantSku(string sku, int productId, int? excludeVariantId = null)
        {
            var result = await _variantService.CheckVariantSkuAsync(sku, productId, excludeVariantId);
            return Json(new { valid = result.IsValid, message = result.Message });
        }
    }
}