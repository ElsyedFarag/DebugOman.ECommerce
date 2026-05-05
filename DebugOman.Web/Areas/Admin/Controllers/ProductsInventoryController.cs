using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsInventoryController : ProductsBaseController
    {
        public ProductsInventoryController(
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
        public async Task<IActionResult> Stock(int id)
        {
            var product = await _productCoreService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Index", "ProductsCRUD");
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Stock(int id, int quantity, int reservedQuantity, int minimumStockThreshold)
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

            var oldInventory = await _inventoryService.GetByProductIdAsync(id);
            await _inventoryService.UpdateFullStockAsync(id, quantity, reservedQuantity, minimumStockThreshold);
            var newInventory = await _inventoryService.GetByProductIdAsync(id);

            await _auditLogService.LogUpdateAsync(oldInventory, newInventory, GetCurrentUserId(), GetCurrentUserName(), "Inventory", id.ToString());

            TempData["SuccessMessage"] = "Stock updated successfully!";
            return RedirectToAction("Details", "ProductsCRUD", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> AdjustStock(int id, int adjustment)
        {
            var oldInventory = await _inventoryService.GetByProductIdAsync(id);
            if (oldInventory == null)
                return Json(new { success = false, message = "Inventory not found" });

            var newQuantity = oldInventory.Quantity + adjustment;
            if (newQuantity < 0)
                return Json(new { success = false, message = "Cannot reduce stock below zero" });

            await _inventoryService.UpdateStockAsync(id, newQuantity);
            var updatedInventory = await _inventoryService.GetByProductIdAsync(id);

            return Json(new
            {
                success = true,
                newQuantity,
                availableQuantity = updatedInventory?.AvailableQuantity ?? 0
            });
        }
    }
}