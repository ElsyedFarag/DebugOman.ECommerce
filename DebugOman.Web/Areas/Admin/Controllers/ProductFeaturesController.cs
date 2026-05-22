using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using DebugOman.Web.Areas.Admin.Controllers.Products;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductFeaturesController : ProductsBaseController
    {
        public ProductFeaturesController(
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
            IMapper mapper,
            IWebHostEnvironment webHostEnvironment,
            ILogger<ProductsBaseController> logger)
            : base(productCoreService, inventoryService, imageService, ratingService,
                  variantService, tagService, pricingService, productSupplierService,
                  categoryService, brandService, supplierService,
                  mapper, webHostEnvironment, logger , featureService)
        {
        }


        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

        [HttpGet]
        public async Task<IActionResult> Features(int id)
        {
            try
            {
                var product = await _productCoreService.GetByIdAsync(id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction("Index", "Products");
                }

                var assignedFeatures = await _productFeatureService.GetProductFeaturesAsync(id);
                var allFeatures = await _productFeatureService.GetAllFeaturesAsync();

                // تحويل يدوي بدلاً من AutoMapper
                var assignedList = assignedFeatures.Select(f => new ProductFeatureAssignmentViewModel
                {
                    FeatureId = f.Id,
                    Name = f.Name,
                    Icon = f.Icon,
                    Description = f.Description,
                    Value = f.Value
                }).ToList();

                var availableList = allFeatures
                    .Where(f => !assignedFeatures.Any(af => af.Id == f.Id))
                    .Select(f => new ProductFeatureViewModel
                    {
                        Id = f.Id,
                        Name = f.Name,
                        Icon = f.Icon,
                        Description = f.Description
                    }).ToList();

                var viewModel = new ProductFeaturesListViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Name ?? string.Empty,
                    AssignedFeatures = assignedList,
                    AvailableFeatures = availableList
                };

                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = product.Id;

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading features for product ID: {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading features.";
                return RedirectToAction("Index", "Products");
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignFeature([FromBody] AssignFeatureToProductViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
                }

                var result = await _productFeatureService.AssignFeatureToProductAsync(model);

                if (result)
                {
                    var feature = await _productFeatureService.GetFeatureByIdAsync(model.FeatureId);
                    return Json(new { success = true, message = "Feature assigned successfully!" });
                }

                return Json(new { success = false, message = "Feature already assigned to this product." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning feature to product");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFeature(int productId, int featureId)
        {
            try
            {
                var feature = await _productFeatureService.GetFeatureByIdAsync(featureId);
                var result = await _productFeatureService.RemoveFeatureFromProductAsync(productId, featureId);

                if (result)
                {

                    return Json(new { success = true, message = "Feature removed successfully!" });
                }

                return Json(new { success = false, message = "Feature assignment not found." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing feature from product");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateFeatureValue(int productId, int featureId, string value)
        {
            try
            {
                var result = await _productFeatureService.UpdateFeatureValueAsync(productId, featureId, value);

                if (result)
                {
                    var feature = await _productFeatureService.GetFeatureByIdAsync(featureId);
                    return Json(new { success = true, message = "Feature value updated successfully!" });
                }

                return Json(new { success = false, message = "Feature assignment not found." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating feature value");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllFeatures()
        {
            try
            {
                var features = await _productFeatureService.GetAllFeaturesAsync();
                var viewModels = _mapper.Map<IEnumerable<ProductFeatureViewModel>>(features);
                return Json(new { success = true, data = viewModels });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all features");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Feature CRUD Management (Optional - for admin management of features)
        [HttpGet]
        public async Task<IActionResult> ManageFeatures()
        {
            try
            {
                var features = await _productFeatureService.GetAllFeaturesAsync();
                var viewModels = _mapper.Map<IEnumerable<ProductFeatureViewModel>>(features);
                return View(viewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading manage features page");
                TempData["ErrorMessage"] = "An error occurred while loading features.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public IActionResult CreateFeature()
        {
            return View(new CreateProductFeatureViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFeature(CreateProductFeatureViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var feature = _mapper.Map<ProductFeature>(model);
                var createdFeature = await _productFeatureService.CreateFeatureAsync(model);
                TempData["SuccessMessage"] = $"Feature '{model.Name}' created successfully!";
                return RedirectToAction(nameof(ManageFeatures));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating feature");
                ModelState.AddModelError("", "An error occurred while creating the feature.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditFeature(int id)
        {
            try
            {
                var feature = await _productFeatureService.GetFeatureByIdAsync(id);
                if (feature == null)
                {
                    TempData["ErrorMessage"] = "Feature not found.";
                    return RedirectToAction(nameof(ManageFeatures));
                }

                var model = _mapper.Map<UpdateProductFeatureViewModel>(feature);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit feature form");
                TempData["ErrorMessage"] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(ManageFeatures));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFeature(UpdateProductFeatureViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var oldFeature = await _productFeatureService.GetFeatureByIdAsync(model.Id);
                if (oldFeature == null)
                {
                    TempData["ErrorMessage"] = "Feature not found.";
                    return RedirectToAction(nameof(ManageFeatures));
                }

                var feature = _mapper.Map<ProductFeature>(model);
                await _productFeatureService.UpdateFeatureAsync(feature);

                TempData["SuccessMessage"] = "Feature updated successfully!";
                return RedirectToAction(nameof(ManageFeatures));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating feature");
                ModelState.AddModelError("", "An error occurred while updating the feature.");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFeature(int id)
        {
            try
            {
                var feature = await _productFeatureService.GetFeatureByIdAsync(id);
                if (feature == null)
                {
                    return Json(new { success = false, message = "Feature not found." });
                }
                await _productFeatureService.DeleteFeatureAsync(id);

                return Json(new { success = true, message = "Feature deleted successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting feature");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProductFeatures(int productId)
        {
            try
            {
                var features = await _productFeatureService.GetProductFeaturesAsync(productId);

                var data = features.Select(f => new
                {
                    id = f.Id,
                    name = f.Name,
                    icon = f.Icon,
                    description = f.Description,
                    value = f.Value
                });

                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product features for product ID: {ProductId}", productId);
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
