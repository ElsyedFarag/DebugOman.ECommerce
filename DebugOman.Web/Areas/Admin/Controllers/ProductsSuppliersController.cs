using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsSuppliersController : ProductsBaseController
    {
        public ProductsSuppliersController(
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
        public async Task<IActionResult> Suppliers(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            var productSuppliers = await _productSupplierService.GetProductSuppliersAsync(id);
            var availableSuppliers = await _productSupplierService.GetAvailableSuppliersForProductAsync(id);

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = product.Id;
            ViewBag.ProductSuppliers = productSuppliers;
            ViewBag.AvailableSuppliers = new SelectList(availableSuppliers, "Id", "Name");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSupplier(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary)
        {
            if (minimumOrderQuantity < 1)
            {
                TempData["ErrorMessage"] = "Minimum order quantity must be at least 1.";
                return RedirectToAction(nameof(Suppliers), new { id = productId });
            }

            var newAssignment = await _productSupplierService.AssignSupplierToProductAsync(productId, supplierId, purchasePrice, minimumOrderQuantity, leadTimeDays, isPrimary);

            TempData["SuccessMessage"] = "Supplier assigned successfully!";
            return RedirectToAction(nameof(Suppliers), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSupplier(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary)
        {
            var result = await _productSupplierService.UpdateProductSupplierAsync(productId, supplierId, purchasePrice, minimumOrderQuantity, leadTimeDays, isPrimary);
            return Json(new { success = result });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveSupplier(int productId, int supplierId)
        {
            var supplier = await _productSupplierService.GetProductSupplierAsync(productId, supplierId);
            await _productSupplierService.RemoveSupplierFromProductAsync(productId, supplierId);

            if (supplier != null)
            {
                await _auditLogService.LogDeleteAsync(supplier, GetCurrentUserId(), GetCurrentUserName(), "ProductSupplier", $"{productId}-{supplierId}");
            }

            TempData["SuccessMessage"] = "Supplier removed successfully!";
            return RedirectToAction(nameof(Suppliers), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> SetPrimarySupplier(int productId, int supplierId)
        {
            await _productSupplierService.SetPrimarySupplierAsync(productId, supplierId);
            return Json(new { success = true });
        }
    }
}