using DebugOman.Application.Interfaces;
using DebugOman.Application.Services;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductsController : Controller
    {
        private readonly IProductCoreService _productCoreService;
        private readonly IInventoryService _inventoryService;
        private readonly IProductImageService _imageService;
        private readonly IProductRatingService _ratingService;
        private readonly IProductVariantService _variantService;
        private readonly IProductTagService _tagService;
        private readonly IProductPricingService _pricingService;
        private readonly ISupplierService _supplierService;
        private readonly ISupplierProductService _supplierProductService;
        private readonly ICategoryService _categoryService;
        private readonly IBrandService _brandService;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductsController(
            IProductCoreService productCoreService,
            IInventoryService inventoryService,
            IProductImageService imageService,
            IProductRatingService ratingService,
            IProductVariantService variantService,
            IProductTagService tagService,
            IProductPricingService pricingService,
            ICategoryService categoryService,
            IBrandService brandService,
            IWebHostEnvironment webHostEnvironment,
            ISupplierProductService supplierProductService,
            ISupplierService supplierService)
        {
            _productCoreService = productCoreService;
            _inventoryService = inventoryService;
            _imageService = imageService;
            _ratingService = ratingService;
            _variantService = variantService;
            _tagService = tagService;
            _pricingService = pricingService;
            _categoryService = categoryService;
            _brandService = brandService;
            _webHostEnvironment = webHostEnvironment;
            _supplierProductService = supplierProductService;
            _supplierService = supplierService;
        }

        // ========================
        // Basic CRUD Actions
        // ========================
        public async Task<IActionResult> Index(int page = 1, string search = "", string sort = "newest")
        {
            int pageSize = 10;

            System.Linq.Expressions.Expression<Func<Product, bool>>? predicate = null;
            if (!string.IsNullOrWhiteSpace(search))
            {
                predicate = p => p.Name.Contains(search) || p.Sku.Contains(search);
            }

            Func<IQueryable<Product>, IOrderedQueryable<Product>>? orderBy = sort switch
            {
                "name_asc" => q => q.OrderBy(p => p.Name),
                "name_desc" => q => q.OrderByDescending(p => p.Name),
                "price_asc" => q => q.OrderBy(p => p.Price),
                "price_desc" => q => q.OrderByDescending(p => p.Price),
                "oldest" => q => q.OrderBy(p => p.CreatedAt),
                _ => q => q.OrderByDescending(p => p.CreatedAt)
            };

            var (products, totalCount) = await _productCoreService.GetPagedProductsAsync(
                pageNumber: page,
                pageSize: pageSize,
                predicate: predicate,
                orderBy: orderBy);

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.SearchTerm = search;
            ViewBag.CurrentSort = sort;
            ViewBag.TotalCount = totalCount;

            return View(products);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            // استخدام الخدمات المختلفة
            var averageRating = await _ratingService.GetAverageRatingAsync(id);
            var inventory = await _inventoryService.GetByProductIdAsync(id);
            var priceHistory = await _pricingService.GetPriceHistoryAsync(id);
            var suppliers = await _supplierProductService.GetProductSuppliersAsync(id);
            var tags = await _tagService.GetByProductIdAsync(id);

            ViewBag.AverageRating = averageRating;
            ViewBag.Inventory = inventory;
            ViewBag.Suppliers = suppliers;
            ViewBag.PriceHistory = priceHistory.Take(5);
            ViewBag.Tags = tags;

            return View(product);
        }

        // ========================
        // Supplier Actions للمنتج
        // ========================
        public async Task<IActionResult> Suppliers(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var productSuppliers = await _supplierProductService.GetProductSuppliersAsync(id);
            var allSuppliers = await _supplierService.GetActiveSuppliersAsync();

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.ProductSuppliers = productSuppliers;
            ViewBag.AllSuppliers = allSuppliers;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSupplier(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary)
        {
            try
            {
                await _supplierProductService.AssignProductAsync(supplierId, productId, purchasePrice, minimumOrderQuantity, leadTimeDays, isPrimary);
                TempData["Success"] = "Supplier assigned successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Suppliers), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveSupplier(int productId, int supplierId)
        {
            try
            {
                await _supplierProductService.RemoveProductAsync(supplierId, productId);
                TempData["Success"] = "Supplier removed successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Suppliers), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> SetPrimarySupplier(int productId, int supplierId)
        {
            try
            {
                await _supplierProductService.SetPrimarySupplierAsync(productId, supplierId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        public async Task<IActionResult> Create()
        {
            await LoadSelectLists();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            if (!ModelState.IsValid)
            {
                await LoadSelectLists(product.CategoryId, product.BrandId);
                return View(product);
            }

            try
            {
                if (string.IsNullOrEmpty(product.Slug))
                {
                    product.Slug = GenerateSlug(product.Name);
                }

                // إنشاء المنتج أولاً
                var createdProduct = await _productCoreService.CreateAsync(product);

                // بعد إنشاء المنتج، نقوم بإنشاء الـ Inventory الخاص به
                await _inventoryService.UpdateFullStockAsync(createdProduct.Id, 0, 0, 0);

                TempData["Success"] = "Product created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadSelectLists(product.CategoryId, product.BrandId);
                return View(product);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            await LoadSelectLists(product.CategoryId, product.BrandId);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadSelectLists(product.CategoryId, product.BrandId);
                return View(product);
            }

            try
            {
                if (string.IsNullOrEmpty(product.Slug))
                {
                    product.Slug = GenerateSlug(product.Name);
                }

                await _productCoreService.UpdateAsync(product);
                TempData["Success"] = "Product updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadSelectLists(product.CategoryId, product.BrandId);
                return View(product);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var inventory = await _inventoryService.GetByProductIdAsync(id);
            ViewBag.Inventory = inventory;

            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _productCoreService.SoftDeleteAsync(id);
                TempData["Success"] = "Product deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // ========================
        // Bulk Operations
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(int[] productIds)
        {
            if (productIds != null && productIds.Any())
            {
                await _productCoreService.BulkDeleteAsync(productIds);
                TempData["Success"] = $"{productIds.Length} products deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(int[] productIds, bool isActive)
        {
            if (productIds != null && productIds.Any())
            {
                await _productCoreService.BulkUpdateStatusAsync(productIds, isActive);
                TempData["Success"] = $"{productIds.Length} products updated successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // AJAX Actions
        // ========================
        [HttpPost]
        public async Task<IActionResult> ToggleFeatured(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product != null)
            {
                product.IsFeatured = !product.IsFeatured;
                await _productCoreService.UpdateAsync(product);
                return Json(new { success = true, isFeatured = product.IsFeatured });
            }
            return Json(new { success = false });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product != null)
            {
                product.IsActive = !product.IsActive;
                await _productCoreService.UpdateAsync(product);
                return Json(new { success = true, isActive = product.IsActive });
            }
            return Json(new { success = false });
        }

        // ========================
        // Inventory Actions
        // ========================
        public async Task<IActionResult> Stock(int id)
        {
            var inventory = await _inventoryService.GetByProductIdAsync(id);
            var product = await _productCoreService.GetByIdAsync(id);

            if (product == null)
                return NotFound();

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;

            if (inventory == null)
            {
                inventory = new Inventory
                {
                    ProductId = id,
                    Quantity = 0,
                    ReservedQuantity = 0,
                    SoldQuantity = 0,
                    MinimumStockThreshold = 0,
                    StockStatus = StockStatus.OutOfStock,
                    UpdatedAt = DateTime.UtcNow
                };
            }

            return View(inventory);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Stock(int id, int quantity, int reservedQuantity, int minimumStockThreshold)
        {
            try
            {
                await _inventoryService.UpdateFullStockAsync(id, quantity, reservedQuantity, minimumStockThreshold);
                TempData["Success"] = "Stock updated successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Rating Actions
        // ========================
        public async Task<IActionResult> Ratings(int id)
        {
            var ratings = await _ratingService.GetProductRatingsAsync(id);
            var product = await _productCoreService.GetByIdAsync(id);

            if (product == null)
                return NotFound();

            ViewBag.ProductName = product.Name;
            ViewBag.productId = product.Id;
            ViewBag.AverageRating = await _ratingService.GetAverageRatingAsync(id);
            ViewBag.TotalRatings = ratings.Count();

            return View(ratings);
        }

        // ========================
        // Image Actions
        // ========================
        public async Task<IActionResult> Images(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var images = await _imageService.GetByProductIdAsync(id);
            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;

            return View(images);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddImages(int productId, IFormFileCollection imageFiles, string? altText, bool setFirstAsPrimary)
        {
            try
            {
                if (imageFiles == null || imageFiles.Count == 0)
                {
                    TempData["Error"] = "Please select at least one image to upload.";
                    return RedirectToAction(nameof(Images), new { id = productId });
                }

                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "products");
                var uploadedImages = await _imageService.AddImagesAsync(productId, imageFiles, uploadsFolder, altText, setFirstAsPrimary);

                TempData["Success"] = $"{uploadedImages.Count()} image(s) uploaded successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Images), new { id = productId });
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
            var result = await _imageService.UpdateAltTextAsync(imageId, altText);
            return Json(new { success = result });
        }

        [HttpPost]
        public async Task<IActionResult> BulkDeleteImages([FromBody] BulkDeleteImagesRequest request)
        {
            try
            {
                var deletedCount = await _imageService.BulkDeleteImagesAsync(request.ImageIds, request.ProductId, _webHostEnvironment.WebRootPath);
                return Json(new { success = true, count = deletedCount });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteImage(int imageId, int productId)
        {
            var image = await _imageService.GetByIdAsync(imageId);
            if (image == null)
            {
                TempData["Error"] = "Image not found!";
                return RedirectToAction(nameof(Images), new { id = productId });
            }

            var filePath = Path.Combine(_webHostEnvironment.WebRootPath, image.ImageUrl.TrimStart('/'));
            await _imageService.DeleteImageWithFileAsync(imageId, filePath);

            TempData["Success"] = "Image deleted successfully!";
            return RedirectToAction(nameof(Images), new { id = productId });
        }

        // ========================
        // Variant Actions
        // ========================
        public async Task<IActionResult> Variants(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var variants = await _variantService.GetByProductIdAsync(id);
            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.BasePrice = product.Price;
            return View(variants);
        }

        public async Task<IActionResult> AddVariant(int productId)
        {
            var product = await _productCoreService.GetByIdAsync(productId);
            if (product == null)
                return NotFound();

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = productId;

            var variant = new ProductVariant
            {
                ProductId = productId,
                Quantity = 0,
                PriceAdjustment = 0
            };

            return View(variant);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVariant(ProductVariant variant)
        {
            ModelState.Remove("ImageUrl");
            ModelState.Remove("Product");

            if (!ModelState.IsValid)
            {
                var product = await _productCoreService.GetByIdAsync(variant.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.ProductId = variant.ProductId;
                return View(variant);
            }

            try
            {
                if (!string.IsNullOrEmpty(variant.AttributesJson))
                {
                    try
                    {
                        JsonSerializer.Deserialize<Dictionary<string, string>>(variant.AttributesJson);
                    }
                    catch
                    {
                        ModelState.AddModelError("AttributesJson", "Invalid JSON format.");
                        var product = await _productCoreService.GetByIdAsync(variant.ProductId);
                        ViewBag.ProductName = product?.Name;
                        ViewBag.ProductId = variant.ProductId;
                        return View(variant);
                    }
                }

                await _variantService.AddAsync(variant);
                TempData["Success"] = "Variant added successfully!";
                return RedirectToAction(nameof(Variants), new { id = variant.ProductId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                var product = await _productCoreService.GetByIdAsync(variant.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.ProductId = variant.ProductId;
                return View(variant);
            }
        }

        public async Task<IActionResult> EditVariant(int id)
        {
            var variant = await _variantService.GetByIdAsync(id);
            if (variant == null)
                return NotFound();

            var product = await _productCoreService.GetByIdAsync(variant.ProductId);
            ViewBag.ProductName = product?.Name;
            ViewBag.ProductId = variant.ProductId;

            return View(variant);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVariant(int id, ProductVariant variant)
        {
            if (id != variant.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                var product = await _productCoreService.GetByIdAsync(variant.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.ProductId = variant.ProductId;
                return View(variant);
            }

            try
            {
                if (!string.IsNullOrEmpty(variant.AttributesJson))
                {
                    try
                    {
                        JsonSerializer.Deserialize<Dictionary<string, string>>(variant.AttributesJson);
                    }
                    catch
                    {
                        ModelState.AddModelError("AttributesJson", "Invalid JSON format.");
                        var product = await _productCoreService.GetByIdAsync(variant.ProductId);
                        ViewBag.ProductName = product?.Name;
                        ViewBag.ProductId = variant.ProductId;
                        return View(variant);
                    }
                }

                await _variantService.UpdateAsync(variant);
                TempData["Success"] = "Variant updated successfully!";
                return RedirectToAction(nameof(Variants), new { id = variant.ProductId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                var product = await _productCoreService.GetByIdAsync(variant.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.ProductId = variant.ProductId;
                return View(variant);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVariant(int id, int productId)
        {
            try
            {
                await _variantService.DeleteAsync(id);
                TempData["Success"] = "Variant deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Variants), new { id = productId });
        }

        // ========================
        // Tag Actions
        // ========================
        public async Task<IActionResult> Tags(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var tags = await _tagService.GetByProductIdAsync(id);
            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.Tags = tags;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTag(int productId, string tag)
        {
            if (!string.IsNullOrWhiteSpace(tag))
            {
                await _tagService.AddTagAsync(productId, tag);
                TempData["Success"] = "Tag added successfully!";
            }
            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveTag(int productId, string tag)
        {
            await _tagService.RemoveTagAsync(productId, tag);
            TempData["Success"] = "Tag removed successfully!";
            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearAllTags(int productId)
        {
            var tags = await _tagService.GetByProductIdAsync(productId);
            foreach (var tag in tags)
            {
                await _tagService.RemoveTagAsync(productId, tag);
            }
            TempData["Success"] = "All tags removed successfully!";
            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        // ========================
        // Pricing Actions
        // ========================
        public async Task<IActionResult> PriceHistory(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var priceHistory = await _pricingService.GetPriceHistoryAsync(id);
            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            return View(priceHistory);
        }
        // POST: Admin/Products/ApplyDiscount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyDiscount(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                await _pricingService.ApplyDiscountAsync(productId, discountPercentage, startDate, endDate);
                TempData["Success"] = $"Discount of {discountPercentage}% applied successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(PriceHistory), new { id = productId });
        }

        // POST: Admin/Products/RemoveDiscount
        [HttpPost]
        public async Task<IActionResult> RemoveDiscount(int productId)
        {
            try
            {
                await _pricingService.RemoveDiscountAsync(productId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // POST: Admin/Products/ExportPriceHistory
        [HttpPost]
        public async Task<IActionResult> ExportPriceHistory(int productId)
        {
            var priceHistory = await _pricingService.GetPriceHistoryAsync(productId);
            var product = await _productCoreService.GetByIdAsync(productId);

            // Create CSV
            var csv = new StringBuilder();
            csv.AppendLine("Date,Old Price,New Price,Change,Change %");

            foreach (var history in priceHistory.OrderByDescending(h => h.ChangedAt))
            {
                var change = history.NewPrice - history.OldPrice;
                var changePercent = history.OldPrice > 0 ? (change / history.OldPrice) * 100 : 0;

                csv.AppendLine($"\"{history.ChangedAt:yyyy-MM-dd HH:mm:ss}\",{history.OldPrice},{history.NewPrice},{change},{changePercent:F2}");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"PriceHistory_{product?.Name}_{DateTime.Now:yyyyMMdd}.csv");
        }
        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            var product = await _productCoreService.GetByIdAsync(productId);
            if (product == null)
                return Json(new { success = false });

            return Json(new { success = true, price = product.Price });
        }

        [HttpPost]
        public async Task<IActionResult> UploadVariantImage(IFormFile image, int productId)
        {
            try
            {
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "variants");
                var uniqueFileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(image.FileName)}";

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await image.CopyToAsync(fileStream);
                }

                var imageUrl = $"/uploads/variants/{uniqueFileName}";
                return Json(new { success = true, imageUrl });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Helper Methods
        // ========================
        private async Task LoadSelectLists(int? selectedCategoryId = null, int? selectedBrandId = null)
        {
            var categories = await _categoryService.GetAllAsync();
            var brands = await _brandService.GetAllAsync();

            ViewBag.CategoryId = new SelectList(categories, "Id", "Name", selectedCategoryId);
            ViewBag.BrandId = new SelectList(brands, "Id", "Name", selectedBrandId);
            ViewBag.Conditions = new SelectList(Enum.GetValues(typeof(ProductCondition)));
        }

        private string GenerateSlug(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            var slug = name.ToLower().Trim();
            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"\s+", "-");
            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"-+", "-");

            return slug;
        }
    }

    public class BulkDeleteImagesRequest
    {
        public List<int> ImageIds { get; set; } = new();
        public int ProductId { get; set; }
    }
}