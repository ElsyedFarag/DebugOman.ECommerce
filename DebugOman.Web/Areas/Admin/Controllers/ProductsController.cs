using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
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
        #region Private Fields
        private readonly IProductCoreService _productCoreService;
        private readonly IInventoryService _inventoryService;
        private readonly IProductImageService _imageService;
        private readonly IProductRatingService _ratingService;
        private readonly IProductVariantService _variantService;
        private readonly IProductTagService _tagService;
        private readonly IProductPricingService _pricingService;
        private readonly IProductSupplierService _productSupplierService;
        private readonly ICategoryService _categoryService;
        private readonly IBrandService _brandService;
        private readonly ISupplierService _supplierService;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<ProductsController> _logger;
        #endregion

        #region Constructor
        public ProductsController(
            IProductCoreService productCoreService,
            IInventoryService inventoryService,
            IProductImageService imageService,
            IProductRatingService ratingService,
            IProductVariantService variantService,
            IProductTagService tagService,
            IProductPricingService pricingService,
            IProductSupplierService productSupplierService,
            ICategoryService categoryService,
            IBrandService brandService,
            ISupplierService supplierService,
            IMapper mapper,
            IWebHostEnvironment webHostEnvironment,
            ILogger<ProductsController> logger)
        {
            _productCoreService = productCoreService;
            _inventoryService = inventoryService;
            _imageService = imageService;
            _ratingService = ratingService;
            _variantService = variantService;
            _tagService = tagService;
            _pricingService = pricingService;
            _productSupplierService = productSupplierService;
            _categoryService = categoryService;
            _brandService = brandService;
            _supplierService = supplierService;
            _mapper = mapper;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }
        #endregion

        #region Main CRUD Operations

        [HttpGet]
        public async Task<IActionResult> Index(
            int page = 1,
            int pageSize = 20,
            string? search = null,
            int? categoryId = null,
            int? brandId = null,
            string? sortBy = null,
            bool desc = false)
        {
            try
            {
                var viewModel = await _productCoreService.GetPagedProductsAsync(page, pageSize, search, categoryId, brandId, sortBy, desc);

                ViewBag.Categories = new SelectList(await _categoryService.GetCategoriesSelectList(), "Id", "Name");
                ViewBag.Brands = new SelectList(await _brandService.GetBrandsSelectList(), "Id", "Name");
                ViewBag.CurrentPage = page;
                ViewBag.PageSize = pageSize;
                ViewBag.SearchTerm = search;
                ViewBag.CategoryId = categoryId;
                ViewBag.BrandId = brandId;
                ViewBag.SortBy = sortBy;
                ViewBag.SortDescending = desc;

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading products index");
                TempData["ErrorMessage"] = "An error occurred while loading products.";
                return View(new ProductListViewModel());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var inventory = await _inventoryService.GetByProductIdAsync(id);
                var priceHistory = await _pricingService.GetPriceHistoryAsync(id);
                var tags = await _tagService.GetByProductIdAsync(id);
                var suppliers = await _productSupplierService.GetProductSuppliersAsync(id);
                var ratings = await _ratingService.GetProductRatingsAsync(id);
                var variants = await _variantService.GetByProductIdAsync(id);

                ViewBag.Inventory = inventory;
                ViewBag.PriceHistory = priceHistory.Take(5);
                ViewBag.Tags = tags;
                ViewBag.Suppliers = suppliers;
                ViewBag.RatingsCount = ratings.Count();
                ViewBag.AverageRating = ratings.Any() ? ratings.Average(r => r.Stars) : 0;
                ViewBag.VariantsCount = variants.Count();

                return View(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading product details for ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading product details.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                var viewModel = new ProductCreateViewModel();
                await LoadCreateSelectLists(viewModel);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create product form");
                TempData["ErrorMessage"] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductCreateViewModel model)
        {
            if (model == null)
            {
                return BadRequest();
            }

            model.CreatedBy = User.Identity?.Name ?? "System";

            if (!ModelState.IsValid)
            {
                await LoadCreateSelectLists(model);
                return View(model);
            }

            try
            {
                if (!await _productCoreService.IsSkuUniqueAsync(model.Sku))
                {
                    ModelState.AddModelError(nameof(model.Sku), "SKU already exists. Please use a unique SKU.");
                    await LoadCreateSelectLists(model);
                    return View(model);
                }

                var createdProduct = await _productCoreService.CreateAsync(model);

                if (!model.IsDigital)
                {
                    await _inventoryService.UpdateFullStockAsync(createdProduct.Id, 0, 0, 5);
                }

                TempData["SuccessMessage"] = $"Product '{createdProduct.Name}' created successfully!";

                if (model.AddImagesAfterCreate)
                {
                    return RedirectToAction(nameof(Images), new { id = createdProduct.Id });
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                ModelState.AddModelError("", "An error occurred while creating the product. Please try again.");
                await LoadCreateSelectLists(model);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = product.Id,
                    Sku = product.Sku,
                    Name = product.Name,
                    Slug = product.Slug,
                    ShortDescription = product.ShortDescription,
                    LongDescription = product.LongDescription,
                    Price = product.Price,
                    CompareAtPrice = product.CompareAtPrice,
                    CostPerUnit = product.CostPerUnit,
                    DiscountPercentage = product.DiscountPercentage,
                    DiscountStartDate = product.DiscountStartDate,
                    DiscountEndDate = product.DiscountEndDate,
                    Condition = product.Condition,
                    IsActive = product.IsActive,
                    IsPublished = product.IsPublished,
                    IsFeatured = product.IsFeatured,
                    IsDigital = product.IsDigital,
                    AllowPreOrder = product.AllowPreOrder,    
                    AllowBackOrder = product.AllowBackOrder,
                    BrandId = product.BrandId,
                    CategoryId = product.CategoryId,
                    MetaTitle = product.MetaTitle,
                    MetaDescription = product.MetaDescription,
                    MetaKeywords = product.MetaKeywords
                };

                await LoadEditSelectLists(updateModel);
                return View(updateModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductUpdateViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadEditSelectLists(model);
                return View(model);
            }

            try
            {
                model.UpdatedBy = User.Identity?.Name ?? "System";
                await _productCoreService.UpdateAsync(model);

                TempData["SuccessMessage"] = "Product updated successfully!";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product ID: {ProductId}", id);
                ModelState.AddModelError("", ex.Message);
                await LoadEditSelectLists(model);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var inventory = await _inventoryService.GetByProductIdAsync(id);
                var hasOrders = await _productCoreService.HasOrdersAsync(id);

                ViewBag.Inventory = inventory;
                ViewBag.HasOrders = hasOrders;

                return View(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading the delete confirmation.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _productCoreService.SoftDeleteAsync(id);

                TempData["SuccessMessage"] = $"Product '{product.Name}' deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while deleting the product.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var images = await _imageService.GetByProductIdAsync(id);
                foreach (var image in images)
                {
                    var filePath = Path.Combine(_webHostEnvironment.WebRootPath, image.ImageUrl.TrimStart('/'));
                    await _imageService.DeleteImageWithFileAsync(image.Id, filePath);
                }

                await _productCoreService.DeleteAsync(id);

                TempData["SuccessMessage"] = $"Product '{product.Name}' permanently deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error permanently deleting product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while permanently deleting the product.";
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion

        #region Bulk Operations

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(int[] productIds)
        {
            try
            {
                if (productIds != null && productIds.Length > 0)
                {
                    await _productCoreService.BulkDeleteAsync(productIds);
                    TempData["SuccessMessage"] = $"{productIds.Length} products deleted successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "No products selected for deletion.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk delete");
                TempData["ErrorMessage"] = "An error occurred during bulk delete.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(int[] productIds, bool isActive)
        {
            try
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk status update");
                TempData["ErrorMessage"] = "An error occurred during bulk status update.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateFeatured(int[] productIds, bool isFeatured)
        {
            try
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk featured update");
                TempData["ErrorMessage"] = "An error occurred during bulk featured update.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateCategory(int[] productIds, int categoryId)
        {
            try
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk category update");
                TempData["ErrorMessage"] = "An error occurred during bulk category update.";
            }

            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region AJAX Actions

        [HttpPost]
        public async Task<IActionResult> ToggleFeatured(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = product.Id,
                    Sku = product.Sku,
                    Name = product.Name,
                    Slug = product.Slug,
                    IsFeatured = !product.IsFeatured,
                    IsActive = product.IsActive,
                    IsPublished = product.IsPublished,
                    Price = product.Price,
                    Condition = product.Condition
                };

                await _productCoreService.UpdateAsync(updateModel);

                return Json(new { success = true, isFeatured = !product.IsFeatured });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling featured status for product ID: {ProductId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = product.Id,
                    Sku = product.Sku,
                    Name = product.Name,
                    Slug = product.Slug,
                    IsFeatured = product.IsFeatured,
                    IsActive = !product.IsActive,
                    IsPublished = product.IsPublished,
                    Price = product.Price,
                    Condition = product.Condition
                };

                await _productCoreService.UpdateAsync(updateModel);

                return Json(new { success = true, isActive = !product.IsActive });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling status for product ID: {ProductId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> TogglePublish(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = product.Id,
                    Sku = product.Sku,
                    Name = product.Name,
                    Slug = product.Slug,
                    IsFeatured = product.IsFeatured,
                    IsActive = product.IsActive,
                    IsPublished = !product.IsPublished,
                    Price = product.Price,
                    Condition = product.Condition
                };

                await _productCoreService.UpdateAsync(updateModel);

                return Json(new { success = true, isPublished = !product.IsPublished });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling publish status for product ID: {ProductId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> CheckSku(string sku, int? excludeId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sku))
                {
                    return Json(new { valid = false, message = "SKU is required" });
                }

                var isUnique = await _productCoreService.IsSkuUniqueAsync(sku, excludeId);
                return Json(new { valid = isUnique });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking SKU uniqueness");
                return Json(new { valid = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> CheckSlug(string slug, int? excludeId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(slug))
                {
                    return Json(new { valid = false, message = "Slug is required" });
                }

                var isUnique = await _productCoreService.IsSlugUniqueAsync(slug, excludeId);
                return Json(new { valid = isUnique });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking slug uniqueness");
                return Json(new { valid = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(productId);
                if (product == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                return Json(new
                {
                    success = true,
                    price = product.Price,
                    discountedPrice = product.HasActiveDiscount ? product.DiscountedPrice : product.Price,
                    hasDiscount = product.HasActiveDiscount,
                    discountPercentage = product.DiscountPercentage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product price");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Inventory Actions

        [HttpGet]
        public async Task<IActionResult> Stock(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var inventory = await _inventoryService.GetByProductIdAsync(id);
                if (inventory == null)
                {
                    inventory = new Inventory
                    {
                        ProductId = id,
                        Quantity = 0,
                        ReservedQuantity = 0,
                        SoldQuantity = 0,
                        MinimumStockThreshold = 5,
                        StockStatus = StockStatus.OutOfStock,
                        CreatedAt = DateTime.UtcNow
                    };
                }

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;
                ViewBag.IsDigital = product.IsDigital;

                return View(inventory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading stock page for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading stock information.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Stock(int id, int quantity, int reservedQuantity, int minimumStockThreshold)
        {
            try
            {
                if (quantity < 0)
                {
                    TempData["ErrorMessage"] = "Quantity cannot be negative.";
                    return RedirectToAction(nameof(Stock), new { id });
                }

                if (reservedQuantity < 0)
                {
                    TempData["ErrorMessage"] = "Reserved quantity cannot be negative.";
                    return RedirectToAction(nameof(Stock), new { id });
                }

                if (reservedQuantity > quantity)
                {
                    TempData["ErrorMessage"] = "Reserved quantity cannot exceed available quantity.";
                    return RedirectToAction(nameof(Stock), new { id });
                }

                await _inventoryService.UpdateFullStockAsync(id, quantity, reservedQuantity, minimumStockThreshold);

                TempData["SuccessMessage"] = "Stock updated successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating stock for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Stock), new { id });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AdjustStock(int id, int adjustment)
        {
            try
            {
                var inventory = await _inventoryService.GetByProductIdAsync(id);
                if (inventory == null)
                {
                    return Json(new { success = false, message = "Inventory not found" });
                }

                var newQuantity = inventory.Quantity + adjustment;
                if (newQuantity < 0)
                {
                    return Json(new { success = false, message = "Cannot reduce stock below zero" });
                }

                await _inventoryService.UpdateStockAsync(id, newQuantity);
                var updatedInventory = await _inventoryService.GetByProductIdAsync(id);

                return Json(new
                {
                    success = true,
                    newQuantity,
                    availableQuantity = updatedInventory?.AvailableQuantity ?? 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adjusting stock for product ID: {ProductId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Image Actions

        [HttpGet]
        public async Task<IActionResult> Images(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading images for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading images.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddImages(UploadImagesViewModel model)
        {
            try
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
                    model.ProductId,
                    model.Images,
                    uploadsFolder,
                    model.GlobalAltText,
                    model.SetFirstAsPrimary);

                TempData["SuccessMessage"] = $"{uploadedImages.Count()} image(s) uploaded successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading images for product ID: {ProductId}", model.ProductId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Images), new { id = model.ProductId });
        }

        [HttpPost]
        public async Task<IActionResult> SetPrimaryImage(int productId, int imageId)
        {
            try
            {
                await _imageService.SetPrimaryImageAsync(productId, imageId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting primary image");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAltText(int imageId, string altText)
        {
            try
            {
                var result = await _imageService.UpdateAltTextAsync(imageId, altText ?? string.Empty);
                return Json(new { success = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating alt text for image ID: {ImageId}", imageId);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ReorderImages(int productId, [FromBody] Dictionary<int, int> orderMap)
        {
            try
            {
                if (orderMap == null || orderMap.Count == 0)
                {
                    return Json(new { success = false, message = "No order data provided" });
                }

                await _imageService.ReorderImagesAsync(productId, orderMap);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering images");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteImage(int imageId, int productId)
        {
            try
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting image ID: {ImageId}", imageId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Images), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> BulkDeleteImages([FromBody] BulkDeleteImagesViewModel request)
        {
            try
            {
                if (request?.ImageIds == null || request.ImageIds.Count == 0)
                {
                    return Json(new { success = false, error = "No images selected" });
                }

                var deletedCount = await _imageService.BulkDeleteImagesAsync(
                    request.ImageIds,
                    request.ProductId,
                    _webHostEnvironment.WebRootPath);

                return Json(new { success = true, count = deletedCount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk delete images");
                return Json(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region Variant Actions

        [HttpGet]
        public async Task<IActionResult> Variants(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var variants = await _variantService.GetByProductIdAsync(id);

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;
                ViewBag.BasePrice = product.Price;
                ViewBag.HasVariants = variants.Any();

                return View(variants);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading variants for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading variants.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> AddVariant(int productId)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(productId);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading add variant form");
                TempData["ErrorMessage"] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(Variants), new { id = productId });
            }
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

            try
            {
                await _variantService.AddAsync(model);
                TempData["SuccessMessage"] = "Variant added successfully!";
                return RedirectToAction(nameof(Variants), new { id = model.ProductId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding variant");
                ModelState.AddModelError("", ex.Message);

                var product = await _productCoreService.GetByIdAsync(model.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.ProductId = model.ProductId;
                ViewBag.BasePrice = product?.Price ?? 0;
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditVariant(int id)
        {
            try
            {
                var variant = await _variantService.GetByIdAsync(id);
                if (variant == null)
                {
                    TempData["ErrorMessage"] = "Variant not found.";
                    return RedirectToAction(nameof(Index));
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit variant form for ID: {VariantId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(Index));
            }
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

            try
            {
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
                TempData["SuccessMessage"] = "Variant updated successfully!";
                return RedirectToAction(nameof(Variants), new { id = model.ProductId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating variant ID: {VariantId}", id);
                ModelState.AddModelError("", ex.Message);

                var product = await _productCoreService.GetByIdAsync(model.ProductId);
                ViewBag.ProductName = product?.Name;
                ViewBag.BasePrice = product?.Price ?? 0;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVariant(int id, int productId)
        {
            try
            {
                await _variantService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Variant deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting variant ID: {VariantId}", id);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Variants), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> UploadVariantImage(IFormFile image)
        {
            try
            {
                if (image == null || image.Length == 0)
                {
                    return Json(new { success = false, error = "No image selected" });
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var fileExtension = Path.GetExtension(image.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    return Json(new { success = false, error = "Invalid file type. Only JPG, JPEG, PNG, GIF, and WEBP are allowed." });
                }

                if (image.Length > 5 * 1024 * 1024)
                {
                    return Json(new { success = false, error = "File size cannot exceed 5MB" });
                }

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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading variant image");
                return Json(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region Tag Actions

        [HttpGet]
        public async Task<IActionResult> Tags(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var tags = await _tagService.GetByProductIdAsync(id);
                var popularTags = await _tagService.GetPopularTagsAsync(10);

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;
                ViewBag.Tags = tags;
                ViewBag.PopularTags = popularTags;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading tags for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading tags.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTag(int productId, string tag)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    TempData["ErrorMessage"] = "Tag cannot be empty.";
                    return RedirectToAction(nameof(Tags), new { id = productId });
                }

                await _tagService.AddTagAsync(productId, tag);
                TempData["SuccessMessage"] = "Tag added successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding tag for product ID: {ProductId}", productId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTagsBulk(int productId, string tags)
        {
            try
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

                if (tagList.Count == 0)
                {
                    TempData["ErrorMessage"] = "Please enter valid tags.";
                    return RedirectToAction(nameof(Tags), new { id = productId });
                }

                await _tagService.AddTagsBulkAsync(productId, tagList);
                TempData["SuccessMessage"] = $"Added {tagList.Count} tags successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding bulk tags for product ID: {ProductId}", productId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveTag(int productId, string tag)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    TempData["ErrorMessage"] = "Invalid tag.";
                    return RedirectToAction(nameof(Tags), new { id = productId });
                }

                await _tagService.RemoveTagAsync(productId, tag);
                TempData["SuccessMessage"] = "Tag removed successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing tag for product ID: {ProductId}", productId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearAllTags(int productId)
        {
            try
            {
                var count = await _tagService.RemoveAllTagsAsync(productId);
                TempData["SuccessMessage"] = $"{count} tags removed successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing all tags for product ID: {ProductId}", productId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Tags), new { id = productId });
        }

        #endregion

        #region Rating Actions

        [HttpGet]
        public async Task<IActionResult> Ratings(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var ratings = await _ratingService.GetProductRatingsAsync(id);
                var statistics = await _ratingService.GetRatingStatisticsAsync(id);

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;
                ViewBag.Statistics = statistics;

                return View(ratings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading ratings for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading ratings.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRating(int ratingId, int productId)
        {
            try
            {
                await _ratingService.DeleteRatingAsync(ratingId);
                TempData["SuccessMessage"] = "Rating deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting rating ID: {RatingId}", ratingId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Ratings), new { id = productId });
        }

        #endregion

        #region Pricing Actions

        [HttpGet]
        public async Task<IActionResult> PriceHistory(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var priceHistory = await _pricingService.GetPriceHistoryAsync(id);

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;
                ViewBag.CurrentPrice = product.Price;
                ViewBag.DiscountedPrice = product.HasActiveDiscount ? product.DiscountedPrice : product.Price;

                return View(priceHistory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading price history for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading price history.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyDiscount(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                if (discountPercentage < 0 || discountPercentage > 100)
                {
                    TempData["ErrorMessage"] = "Discount percentage must be between 0 and 100.";
                    return RedirectToAction(nameof(PriceHistory), new { id = productId });
                }

                var start = startDate ?? DateTime.UtcNow;
                var end = endDate ?? start.AddDays(30);

                await _pricingService.ApplyDiscountAsync(productId, discountPercentage, start, end);
                TempData["SuccessMessage"] = $"Discount of {discountPercentage}% applied successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying discount for product ID: {ProductId}", productId);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(PriceHistory), new { id = productId });
        }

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
                _logger.LogError(ex, "Error removing discount for product ID: {ProductId}", productId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePrice(int productId, decimal newPrice, string? reason = null)
        {
            try
            {
                if (newPrice < 0)
                {
                    return Json(new { success = false, error = "Price cannot be negative." });
                }

                await _pricingService.UpdatePriceAsync(productId, newPrice, reason);
                var product = await _productCoreService.GetByIdAsync(productId);
                var discountedPrice = product?.DiscountedPrice ?? newPrice;

                return Json(new { success = true, newPrice, discountedPrice });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating price for product ID: {ProductId}", productId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportPriceHistory(int productId)
        {
            try
            {
                var priceHistory = await _pricingService.GetPriceHistoryAsync(productId);
                var product = await _productCoreService.GetByIdAsync(productId);

                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting price history for product ID: {ProductId}", productId);
                TempData["ErrorMessage"] = "An error occurred while exporting price history.";
                return RedirectToAction(nameof(PriceHistory), new { id = productId });
            }
        }

        #endregion

        #region Supplier Actions

        [HttpGet]
        public async Task<IActionResult> Suppliers(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var productSuppliers = await _productSupplierService.GetProductSuppliersAsync(id);
                var availableSuppliers = await _productSupplierService.GetAvailableSuppliersForProductAsync(id);

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;
                ViewBag.ProductSuppliers = productSuppliers;
                ViewBag.AvailableSuppliers = new SelectList(availableSuppliers, "Id", "Name");

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading suppliers for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading suppliers.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSupplier(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary)
        {
            try
            {
                if (minimumOrderQuantity < 1)
                {
                    TempData["ErrorMessage"] = "Minimum order quantity must be at least 1.";
                    return RedirectToAction(nameof(Suppliers), new { id = productId });
                }

                if (leadTimeDays < 0 || leadTimeDays > 365)
                {
                    TempData["ErrorMessage"] = "Lead time must be between 0 and 365 days.";
                    return RedirectToAction(nameof(Suppliers), new { id = productId });
                }

                await _productSupplierService.AssignSupplierToProductAsync(productId, supplierId, purchasePrice, minimumOrderQuantity, leadTimeDays, isPrimary);
                TempData["SuccessMessage"] = "Supplier assigned successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning supplier to product");
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Suppliers), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSupplier(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary)
        {
            try
            {
                var result = await _productSupplierService.UpdateProductSupplierAsync(productId, supplierId, purchasePrice, minimumOrderQuantity, leadTimeDays, isPrimary);
                return Json(new { success = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating supplier for product");
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveSupplier(int productId, int supplierId)
        {
            try
            {
                await _productSupplierService.RemoveSupplierFromProductAsync(productId, supplierId);
                TempData["SuccessMessage"] = "Supplier removed successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing supplier from product");
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Suppliers), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> SetPrimarySupplier(int productId, int supplierId)
        {
            try
            {
                await _productSupplierService.SetPrimarySupplierAsync(productId, supplierId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting primary supplier");
                return Json(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region Export Actions

        [HttpGet]
        public async Task<IActionResult> Export(string format = "csv", string? search = null, int? categoryId = null, int? brandId = null)
        {
            try
            {
                var products = await _productCoreService.GetAllFilteredAsync(search, categoryId, brandId);
                var productsList = products.ToList();

                if (!productsList.Any())
                {
                    TempData["ErrorMessage"] = "No products found to export.";
                    return RedirectToAction(nameof(Index));
                }

                if (format.ToLower() == "excel")
                {
                    var excelData = await GenerateExcelExport(productsList);
                    return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Products_{DateTime.Now:yyyyMMdd}.xlsx");
                }

                var csv = GenerateCsvExport(productsList);
                var bytes = Encoding.UTF8.GetBytes(csv);
                return File(bytes, "text/csv", $"Products_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting products");
                TempData["ErrorMessage"] = "An error occurred while exporting products.";
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion

        #region Private Methods

        private async Task LoadCreateSelectLists(ProductCreateViewModel model)
        {
            model.CategoriesList = new SelectList(await _categoryService.GetCategoriesSelectList(), "Id", "Name", model.CategoryId);
            model.BrandsList = new SelectList(await _brandService.GetBrandsSelectList(), "Id", "Name", model.BrandId);
            model.ConditionsList = new SelectList(Enum.GetValues(typeof(ProductCondition))
                .Cast<ProductCondition>()
                .Select(c => new { Id = (int)c, Name = c.ToString() }), "Id", "Name", (int)model.Condition);
        }

        private async Task LoadEditSelectLists(ProductUpdateViewModel model)
        {
            ViewBag.CategoriesList = new SelectList(await _categoryService.GetCategoriesSelectList(), "Id", "Name", model.CategoryId);
            ViewBag.BrandsList = new SelectList(await _brandService.GetBrandsSelectList(), "Id", "Name", model.BrandId);
            ViewBag.ConditionsList = new SelectList(Enum.GetValues(typeof(ProductCondition))
                .Cast<ProductCondition>()
                .Select(c => new { Id = (int)c, Name = c.ToString() }), "Id", "Name", (int)model.Condition);
        }

        private string GenerateCsvExport(IEnumerable<ProductViewModel> products)
        {
            var csv = new StringBuilder();
            csv.AppendLine("ID,SKU,Name,Price,CompareAtPrice,Discount%,Category,Brand,Stock,Status,Published,Featured,CreatedAt");

            foreach (var product in products)
            {
                var safeName = product.Name?.Replace("\"", "\"\"") ?? "";
                var safeSku = product.Sku?.Replace("\"", "\"\"") ?? "";
                var safeCategory = product.CategoryName?.Replace("\"", "\"\"") ?? "";
                var safeBrand = product.BrandName?.Replace("\"", "\"\"") ?? "";

                csv.AppendLine($"\"{product.Id}\",\"{safeSku}\",\"{safeName}\",{product.Price},{product.CompareAtPrice},{product.DiscountPercentage},\"{safeCategory}\",\"{safeBrand}\",{product.StockQuantity ?? 0},\"{(product.IsActive ? "Active" : "Inactive")}\",\"{(product.IsPublished ? "Published" : "Draft")}\",\"{(product.IsFeatured ? "Yes" : "No")}\",\"{product.CreatedAt:yyyy-MM-dd HH:mm:ss}\"");
            }

            return csv.ToString();
        }

        private async Task<byte[]> GenerateExcelExport(IEnumerable<ProductViewModel> products)
        {
            // Simplified - you can implement full Excel generation using EPPlus or ClosedXML
            var csv = GenerateCsvExport(products);
            return Encoding.UTF8.GetBytes(csv);
        }

        #endregion
    }

    #region Supporting Models

    public class BulkDeleteImagesViewModel
    {
        public List<int> ImageIds { get; set; } = new();
        public int ProductId { get; set; }
    }

    // OrderLine entity for HasOrders check
    public class OrderLine
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int OrderId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    #endregion
}