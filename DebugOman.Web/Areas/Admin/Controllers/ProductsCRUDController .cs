using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsCRUDController : ProductsBaseController
    {
        public ProductsCRUDController(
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

                // تسجيل عملية عرض قائمة المنتجات
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    null
                );

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading products index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Product", null,
                    $"Failed to load products list: {ex.Message}", null, null,
                    "Products", "Index", false, ex.Message
                );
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
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Product", id.ToString(),
                        $"Product with ID {id} not found", null, null,
                        "Products", "Details", false, "Product not found"
                    );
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

                // تسجيل عملية عرض تفاصيل المنتج
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    id.ToString()
                );

                return View(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading product details for ID: {ProductId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Product", id.ToString(),
                    $"Failed to load product details: {ex.Message}", null, null,
                    "Products", "Details", false, ex.Message
                );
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
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Product", null,
                    $"Failed to load create form: {ex.Message}", null, null,
                    "Products", "Create", false, ex.Message
                );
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

            model.CreatedBy = GetCurrentUserName();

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

                // تسجيل عملية إنشاء منتج جديد
                await _auditLogService.LogCreateAsync(
                    createdProduct,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    createdProduct.Id.ToString()
                );

                TempData["SuccessMessage"] = $"Product '{createdProduct.Name}' created successfully!";

                if (model.AddImagesAfterCreate)
                {
                    return RedirectToAction("Images","ProductsImages", new { id = createdProduct.Id });
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Create", "Product", null,
                    $"Failed to create product: {ex.Message}",
                    JsonSerializer.Serialize(model), null,
                    "Products", "Create", false, ex.Message
                );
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
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Product", id.ToString(),
                        $"Product with ID {id} not found for editing", null, null,
                        "Products", "Edit", false, "Product not found"
                    );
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
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Product", id.ToString(),
                    $"Failed to load edit form: {ex.Message}", null, null,
                    "Products", "Edit", false, ex.Message
                );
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
                var oldProduct = await _productCoreService.GetByIdAsync(id);

                model.UpdatedBy = GetCurrentUserName();
                await _productCoreService.UpdateAsync(model);

                var newProduct = await _productCoreService.GetByIdAsync(id);

                // تسجيل عملية تحديث المنتج
                await _auditLogService.LogUpdateAsync(
                    oldProduct,
                    newProduct,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    id.ToString()
                );

                TempData["SuccessMessage"] = "Product updated successfully!";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product ID: {ProductId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Product", id.ToString(),
                    $"Failed to update product: {ex.Message}",
                    JsonSerializer.Serialize(model), null,
                    "Products", "Edit", false, ex.Message
                );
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

                // تسجيل عملية حذف المنتج (Soft Delete)
                await _auditLogService.LogDeleteAsync(
                    product,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    id.ToString()
                );

                await _productCoreService.SoftDeleteAsync(id);

                TempData["SuccessMessage"] = $"Product '{product.Name}' deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product ID: {ProductId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "Product", id.ToString(),
                    $"Failed to delete product: {ex.Message}", null, null,
                    "Products", "DeleteConfirmed", false, ex.Message
                );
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

                // تسجيل عملية الحذف الدائم
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "PermanentDelete", "Product", id.ToString(),
                    $"Product '{product.Name}' (SKU: {product.Sku}) permanently deleted with all associated data",
                    JsonSerializer.Serialize(product), null,
                    "Products", "PermanentDelete", true, null
                );

                await _productCoreService.DeleteAsync(id);

                TempData["SuccessMessage"] = $"Product '{product.Name}' permanently deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error permanently deleting product ID: {ProductId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "PermanentDelete", "Product", id.ToString(),
                    $"Failed to permanently delete product: {ex.Message}", null, null,
                    "Products", "PermanentDelete", false, ex.Message
                );
                TempData["ErrorMessage"] = "An error occurred while permanently deleting the product.";
                return RedirectToAction(nameof(Index));
            }
        }


        #region AJAX Actions

        [HttpPost]
        public async Task<IActionResult> ToggleFeatured(int id)
        {
            try
            {
                var oldProduct = await _productCoreService.GetByIdAsync(id);
                if (oldProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = oldProduct.Id,
                    Sku = oldProduct.Sku,
                    Name = oldProduct.Name,
                    Slug = oldProduct.Slug,
                    IsFeatured = !oldProduct.IsFeatured,
                    IsActive = oldProduct.IsActive,
                    IsPublished = oldProduct.IsPublished,
                    Price = oldProduct.Price,
                    Condition = oldProduct.Condition
                };

                await _productCoreService.UpdateAsync(updateModel);

                var newProduct = await _productCoreService.GetByIdAsync(id);

                // تسجيل عملية تبديل حالة Featured
                await _auditLogService.LogUpdateAsync(
                    oldProduct,
                    newProduct,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    id.ToString()
                );

                return Json(new { success = true, isFeatured = !oldProduct.IsFeatured });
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
                var oldProduct = await _productCoreService.GetByIdAsync(id);
                if (oldProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = oldProduct.Id,
                    Sku = oldProduct.Sku,
                    Name = oldProduct.Name,
                    Slug = oldProduct.Slug,
                    IsFeatured = oldProduct.IsFeatured,
                    IsActive = !oldProduct.IsActive,
                    IsPublished = oldProduct.IsPublished,
                    Price = oldProduct.Price,
                    Condition = oldProduct.Condition
                };

                await _productCoreService.UpdateAsync(updateModel);

                var newProduct = await _productCoreService.GetByIdAsync(id);

                await _auditLogService.LogUpdateAsync(
                    oldProduct,
                    newProduct,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    id.ToString()
                );

                return Json(new { success = true, isActive = !oldProduct.IsActive });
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
                var oldProduct = await _productCoreService.GetByIdAsync(id);
                if (oldProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var updateModel = new ProductUpdateViewModel
                {
                    Id = oldProduct.Id,
                    Sku = oldProduct.Sku,
                    Name = oldProduct.Name,
                    Slug = oldProduct.Slug,
                    IsFeatured = oldProduct.IsFeatured,
                    IsActive = oldProduct.IsActive,
                    IsPublished = !oldProduct.IsPublished,
                    Price = oldProduct.Price,
                    Condition = oldProduct.Condition
                };

                await _productCoreService.UpdateAsync(updateModel);

                var newProduct = await _productCoreService.GetByIdAsync(id);

                await _auditLogService.LogUpdateAsync(
                    oldProduct,
                    newProduct,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Product",
                    id.ToString()
                );

                return Json(new { success = true, isPublished = !oldProduct.IsPublished });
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

        #region Private Methods

        private async Task LoadCreateSelectLists(ProductCreateViewModel model)
        {
            model.CategoriesList = new SelectList(await _categoryService.GetCategoriesSelectList(), "Id", "Name", model.CategoryId);
            model.BrandsList = new SelectList(await _brandService.GetBrandsSelectList(), "Id", "Name", model.BrandId);
            model.ConditionsList = new SelectList(
                Enum.GetValues(typeof(ProductCondition)).Cast<ProductCondition>()
                    .Select(c => new { Id = (int)c, Name = c.ToString() }),
                "Id", "Name", (int)model.Condition);
        }

        private async Task LoadEditSelectLists(ProductUpdateViewModel model)
        {
            ViewBag.CategoriesList = new SelectList(await _categoryService.GetCategoriesSelectList(), "Id", "Name", model.CategoryId);
            ViewBag.BrandsList = new SelectList(await _brandService.GetBrandsSelectList(), "Id", "Name", model.BrandId);
            ViewBag.ConditionsList = new SelectList(
                Enum.GetValues(typeof(ProductCondition)).Cast<ProductCondition>()
                    .Select(c => new { Id = (int)c, Name = c.ToString() }),
                "Id", "Name", (int)model.Condition);
        }

        private ProductViewModel MapToProductViewModel(Product product, Inventory? inventory, double avgRating, int ratingsCount)
        {
            return new ProductViewModel
            {
                Id = product.Id,
                Sku = product.Sku ?? "",
                Name = product.Name ?? "",
                Slug = product.Slug ?? "",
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
                BrandName = product.Brand?.Name,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name,
                MetaTitle = product.MetaTitle,
                MetaDescription = product.MetaDescription,
                MetaKeywords = product.MetaKeywords,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt,
                CreatedBy = product.CreatedBy,
                UpdatedBy = product.UpdatedBy,
                HasActiveDiscount = product.HasActiveDiscount(),
                DiscountedPrice = product.GetDiscountedPrice(),
                StockQuantity = inventory?.AvailableQuantity ?? 0,
                StockStatus = inventory?.StockStatus.ToString() ?? "Unknown",
                AverageRating = avgRating,
                RatingsCount = ratingsCount,
                PrimaryImageUrl = product.GetPrimaryImageUrl() ?? "",
                PrimaryThumbnailUrl = product.GetPrimaryThumbnailUrl() ?? ""
            };
        }

        private ProductUpdateViewModel MapToUpdateViewModel(Product product)
        {
            return new ProductUpdateViewModel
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
        }

        #endregion
    }
}