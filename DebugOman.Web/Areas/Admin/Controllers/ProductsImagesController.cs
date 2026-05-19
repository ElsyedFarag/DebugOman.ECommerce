using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsImagesController : ProductsBaseController
    {
        public ProductsImagesController(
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
        public async Task<IActionResult> Images(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var images = await _imageService.GetByProductIdAsync(id);
            var uploadModel = new UploadImagesViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name ?? string.Empty
            };

            ViewBag.Images = images;
            ViewBag.PrimaryImage = images.FirstOrDefault(i => i.IsPrimary);

            return View(uploadModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddImages(UploadImagesViewModel model)
        {
            if (model.Images == null || model.Images.Count == 0)
            {
                TempData["ErrorMessage"] = "Please select at least one image to upload.";
                return RedirectToAction(nameof(Images), new { id = model.ProductId });
            }

            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "products");
            Directory.CreateDirectory(uploadsFolder);
            Directory.CreateDirectory(Path.Combine(uploadsFolder, "original"));
            Directory.CreateDirectory(Path.Combine(uploadsFolder, "thumb"));
            Directory.CreateDirectory(Path.Combine(uploadsFolder, "medium"));

            var uploadedImages = await _imageService.AddImagesAsync(
                model.ProductId.Value, model.Images, uploadsFolder,
                model.GlobalAltText, model.SetFirstAsPrimary);

            TempData["SuccessMessage"] = $"{uploadedImages.Count()} image(s) uploaded successfully!";
            return RedirectToAction(nameof(Images), new { id = model.ProductId });
        }

        [HttpPost]
        public async Task<IActionResult> SetPrimaryImage(int productId, int imageId)
        {
            await _imageService.SetPrimaryImageAsync(productId, imageId);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAltText(int imageId, string altText)
        {
            var result = await _imageService.UpdateAltTextAsync(imageId, altText ?? string.Empty);
            return Json(new { success = result });
        }

        [HttpPost]
        public async Task<IActionResult> ReorderImages(int productId, [FromBody] Dictionary<int, int> orderMap)
        {
            await _imageService.ReorderImagesAsync(productId, orderMap);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteImage(int imageId, int productId)
        {
            var image = await _imageService.GetByIdAsync(imageId);
            if (image == null)
            {
                TempData["ErrorMessage"] = "Image not found!";
                return RedirectToAction(nameof(Images), new { id = productId });
            }

            var filePath = Path.Combine(_webHostEnvironment.WebRootPath, image.ImageUrl.TrimStart('/'));
            await _imageService.DeleteImageWithFileAsync(imageId, filePath);

            TempData["SuccessMessage"] = "Image deleted successfully!";
            return RedirectToAction(nameof(Images), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> BulkDeleteImages([FromBody] BulkDeleteImagesViewModel request)
        {
            if (request?.ImageIds == null || request.ImageIds.Count == 0)
            {
                return Json(new { success = false, error = "No images selected" });
            }

            var deletedCount = await _imageService.BulkDeleteImagesAsync(
                request.ImageIds, request.ProductId, _webHostEnvironment.WebRootPath);

            return Json(new { success = true, count = deletedCount });
        }

        public class BulkDeleteImagesViewModel
        {
            public List<int> ImageIds { get; set; } = new();
            public int ProductId { get; set; }
        }
    }
}