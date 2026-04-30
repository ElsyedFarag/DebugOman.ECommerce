using DebugOman.Application.Interfaces;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.ViewModels.Inventory;
using DebugOman.Application.DTOs.Inventory;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class InventoryController : Controller
    {
        private readonly IInventoryService _inventoryService;
        private readonly IProductCoreService _productService;
        private readonly ILogger<InventoryController> _logger;

        public InventoryController(
            IInventoryService inventoryService,
            IProductCoreService productService,
            ILogger<InventoryController> logger)
        {
            _inventoryService = inventoryService;
            _productService = productService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? searchTerm, StockStatus? status, int? categoryId, int page = 1, int pageSize = 20)
        {
            try
            {
                var inventories = (await _inventoryService.GetAllInventoriesAsync()).ToList();
                var summary = await _inventoryService.GetInventorySummaryAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    inventories = inventories.Where(i =>
                        (i.Product?.Name?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (i.Product?.Sku?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
                }

                if (status.HasValue)
                {
                    inventories = inventories.Where(i => i.StockStatus == status.Value).ToList();
                }

                if (categoryId.HasValue)
                {
                    inventories = inventories.Where(i => i.Product?.CategoryId == categoryId.Value).ToList();
                }

                var totalCount = inventories.Count();
                var pagedInventories = inventories
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var viewModel = new InventoryListViewModel
                {
                    Inventories = pagedInventories,
                    Summary = summary,
                    SearchTerm = searchTerm,
                    SelectedStatus = status,
                    SelectedCategoryId = categoryId,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading inventory index");
                TempData["Error"] = "An error occurred while loading inventory data";
                return View(new InventoryListViewModel());
            }
        }

        public async Task<IActionResult> Details(int productId)
        {
            try
            {
                var inventory = await _inventoryService.GetByProductIdAsync(productId);
                if (inventory == null)
                {
                    TempData["Error"] = "Inventory not found";
                    return RedirectToAction(nameof(Index));
                }

                var movements = await _inventoryService.GetInventoryMovementHistoryAsync(productId, DateTime.UtcNow.AddDays(-30));

                var viewModel = new InventoryDetailsViewModel
                {
                    Inventory = inventory,
                    RecentMovements = movements.Take(20),
                    Product = inventory.Product
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading inventory details for product {ProductId}", productId);
                TempData["Error"] = "An error occurred while loading inventory details";
                return RedirectToAction(nameof(Index));
            }
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                var products = await _productService.GetAllAsync();
                if (products == null || !products.Any())
                {
                    TempData["Error"] = "No products found. Please create a product first.";
                    return RedirectToAction("Create", "Product", new { area = "Admin" });
                }

                ViewBag.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} (SKU: {p.Sku})"
                }).ToList();

                return View(new InventoryCreateViewModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading inventory create form");
                TempData["Error"] = "An error occurred while loading the form";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InventoryCreateViewModel model)
        {
            try
            {
                if (model.ProductId <= 0)
                {
                    ModelState.AddModelError("ProductId", "Please select a valid product");
                }

                if (!ModelState.IsValid)
                {
                    var products = await _productService.GetAllAsync();
                    ViewBag.Products = products.Select(p => new SelectListItem
                    {
                        Value = p.Id.ToString(),
                        Text = $"{p.Name} (SKU: {p.Sku})"
                    }).ToList();
                    return View(model);
                }

                var inventory = await _inventoryService.CreateOrUpdateInventoryAsync(
                    model.ProductId,
                    model.Quantity,
                    model.MinimumStockThreshold);

                TempData["Success"] = $"Inventory for product '{inventory.Product?.Name}' has been created successfully";
                return RedirectToAction(nameof(Details), new { productId = model.ProductId });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error while creating inventory");
                ModelState.AddModelError("", ex.Message);

                var products = await _productService.GetAllAsync();
                ViewBag.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} (SKU: {p.Sku})"
                }).ToList();

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating inventory");
                ModelState.AddModelError("", "An error occurred while creating inventory. Please try again.");

                var products = await _productService.GetAllAsync();
                ViewBag.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} (SKU: {p.Sku})"
                }).ToList();

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int productId)
        {
            try
            {
                if (productId <= 0)
                {
                    TempData["Error"] = "Invalid product ID";
                    return RedirectToAction(nameof(Index));
                }

                var inventory = await _inventoryService.GetByProductIdAsync(productId);
                if (inventory == null)
                {
                    TempData["Error"] = "Inventory not found for this product";
                    return RedirectToAction(nameof(Index));
                }

                var model = new InventoryEditViewModel
                {
                    ProductId = inventory.ProductId,
                    Quantity = inventory.Quantity,
                    ReservedQuantity = inventory.ReservedQuantity,
                    SoldQuantity = inventory.SoldQuantity,
                    MinimumStockThreshold = inventory.MinimumStockThreshold,
                    ProductName = inventory.Product?.Name,
                    ProductSku = inventory.Product?.Sku,
                    ProductBrand = inventory.Product?.Brand?.Name,
                    ProductCategory = inventory.Product?.Category?.Name,
                    AvailableQuantity = inventory.AvailableQuantity,
                    StockStatus = inventory.StockStatus
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading inventory edit form for product ID: {ProductId}", productId);
                TempData["Error"] = "An error occurred while loading the form";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(InventoryEditViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var inventory = await _inventoryService.CreateOrUpdateInventoryAsync(
                    model.ProductId,
                    model.Quantity,
                    model.MinimumStockThreshold);

                TempData["Success"] = $"Inventory for product '{inventory.Product?.Name}' has been updated successfully";
                return RedirectToAction(nameof(Details), new { productId = model.ProductId });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error while updating inventory");
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating inventory for product ID: {ProductId}", model.ProductId);
                ModelState.AddModelError("", "An error occurred while updating inventory. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> AdjustStock(int productId)
        {
            try
            {
                var inventory = await _inventoryService.GetByProductIdAsync(productId);
                if (inventory == null)
                {
                    TempData["Error"] = "Inventory not found";
                    return RedirectToAction(nameof(Index));
                }

                var model = new StockAdjustmentViewModel
                {
                    ProductId = productId,
                    ProductName = inventory.Product?.Name,
                    CurrentQuantity = inventory.Quantity,
                    AvailableQuantity = inventory.AvailableQuantity
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading stock adjustment form");
                TempData["Error"] = "An error occurred";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustStock(StockAdjustmentViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(model);

                await _inventoryService.AdjustStockAsync(model.ProductId, model.AdjustmentQuantity, model.Reason);

                TempData["Success"] = $"Stock adjusted by {model.AdjustmentQuantity:+0;-#} successfully";
                return RedirectToAction(nameof(Details), new { productId = model.ProductId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adjusting stock");
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateThreshold(int productId, int threshold)
        {
            try
            {
                await _inventoryService.SetMinimumStockThresholdAsync(productId, threshold);
                TempData["Success"] = "Minimum stock threshold updated successfully";
                return RedirectToAction(nameof(Details), new { productId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating threshold");
                TempData["Error"] = "Failed to update threshold";
                return RedirectToAction(nameof(Details), new { productId });
            }
        }

        public async Task<IActionResult> Reports()
        {
            try
            {
                var lowStock = await _inventoryService.GetLowStockProductsAsync();
                var outOfStock = await _inventoryService.GetOutOfStockProductsAsync();
                var overstocked = await _inventoryService.GetOverStockedProductsAsync();
                var summary = await _inventoryService.GetInventorySummaryAsync();

                var viewModel = new InventoryReportsViewModel
                {
                    LowStockProducts = lowStock,
                    OutOfStockProducts = outOfStock,
                    OverStockedProducts = overstocked,
                    Summary = summary
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading inventory reports");
                TempData["Error"] = "An error occurred while loading reports";
                return View(new InventoryReportsViewModel());
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportReport(StockStatus? status, int? categoryId, int? brandId)
        {
            try
            {
                var filter = new InventoryReportFilter
                {
                    StockStatus = status,
                    CategoryId = categoryId,
                    BrandId = brandId
                };

                var reportData = await _inventoryService.ExportInventoryReportAsync(filter);
                var fileName = $"Inventory_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(reportData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting report");
                TempData["Error"] = "Failed to export report";
                return RedirectToAction(nameof(Reports));
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportLowStock()
        {
            try
            {
                var reportData = await _inventoryService.ExportLowStockReportAsync();
                var fileName = $"Low_Stock_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(reportData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting low stock report");
                TempData["Error"] = "Failed to export low stock report";
                return RedirectToAction(nameof(Reports));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetInventorySummary()
        {
            try
            {
                var summary = await _inventoryService.GetInventorySummaryAsync();
                return Json(new { success = true, data = summary });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting inventory summary");
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> CheckAvailability(int productId, int quantity)
        {
            try
            {
                var availability = await _inventoryService.CheckStockAvailabilityAsync(productId, quantity);
                return Json(new { success = true, data = availability });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking availability");
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> GenerateReorderSuggestions()
        {
            try
            {
                await _inventoryService.GenerateReorderSuggestionsAsync();
                TempData["Success"] = "Reorder suggestions have been generated and notifications sent";
                return RedirectToAction(nameof(Reports));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating reorder suggestions");
                TempData["Error"] = "Failed to generate reorder suggestions";
                return RedirectToAction(nameof(Reports));
            }
        }

        [HttpPost]
        public async Task<IActionResult> RecalculateInventory(int productId)
        {
            try
            {
                var result = await _inventoryService.RecalculateInventoryAsync(productId);
                if (result)
                    TempData["Success"] = "Inventory recalculated successfully";
                else
                    TempData["Error"] = "Failed to recalculate inventory";

                return RedirectToAction(nameof(Details), new { productId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recalculating inventory");
                TempData["Error"] = "An error occurred while recalculating";
                return RedirectToAction(nameof(Details), new { productId });
            }
        }

        [HttpGet]
        public IActionResult BulkUpdate()
        {
            return View(new BulkInventoryUpdateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdate(BulkInventoryUpdateViewModel model)
        {
            try
            {
                if (model.UpdateType == "stock" && model.StockUpdates != null && model.StockUpdates.Any())
                {
                    await _inventoryService.BulkUpdateStockAsync(model.StockUpdates);
                    TempData["Success"] = $"Bulk stock update completed for {model.StockUpdates.Count} products";
                }
                else if (model.UpdateType == "threshold" && model.ThresholdUpdates != null && model.ThresholdUpdates.Any())
                {
                    await _inventoryService.BulkUpdateThresholdsAsync(model.ThresholdUpdates);
                    TempData["Success"] = $"Bulk threshold update completed for {model.ThresholdUpdates.Count} products";
                }
                else if (model.UpdateType == "adjustment" && model.Adjustments != null && model.Adjustments.Any())
                {
                    await _inventoryService.BulkAdjustStockAsync(model.Adjustments, model.AdjustmentReason ?? "Bulk adjustment");
                    TempData["Success"] = $"Bulk stock adjustment completed for {model.Adjustments.Count} products";
                }
                else
                {
                    TempData["Error"] = "No valid updates provided";
                    return View(model);
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk update");
                TempData["Error"] = $"Bulk update failed: {ex.Message}";
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateJson(string updateType, string? stockUpdatesJson, string? thresholdUpdatesJson, string? adjustmentsJson, string? adjustmentReason)
        {
            try
            {
                if (updateType == "stock" && !string.IsNullOrEmpty(stockUpdatesJson))
                {
                    var stockUpdates = System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, int>>(stockUpdatesJson);
                    if (stockUpdates != null && stockUpdates.Any())
                    {
                        await _inventoryService.BulkUpdateStockAsync(stockUpdates);
                        TempData["Success"] = $"Bulk stock update completed for {stockUpdates.Count} products";
                    }
                }
                else if (updateType == "threshold" && !string.IsNullOrEmpty(thresholdUpdatesJson))
                {
                    var thresholdUpdates = System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, int>>(thresholdUpdatesJson);
                    if (thresholdUpdates != null && thresholdUpdates.Any())
                    {
                        await _inventoryService.BulkUpdateThresholdsAsync(thresholdUpdates);
                        TempData["Success"] = $"Bulk threshold update completed for {thresholdUpdates.Count} products";
                    }
                }
                else if (updateType == "adjustment" && !string.IsNullOrEmpty(adjustmentsJson))
                {
                    var adjustments = System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, int>>(adjustmentsJson);
                    if (adjustments != null && adjustments.Any())
                    {
                        await _inventoryService.BulkAdjustStockAsync(adjustments, adjustmentReason ?? "Bulk adjustment");
                        TempData["Success"] = $"Bulk stock adjustment completed for {adjustments.Count} products";
                    }
                }
                else
                {
                    TempData["Error"] = "No valid updates provided";
                    return RedirectToAction(nameof(BulkUpdate));
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk update");
                TempData["Error"] = $"Bulk update failed: {ex.Message}";
                return RedirectToAction(nameof(BulkUpdate));
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportFullReport(StockStatus? status, int? categoryId, int? brandId)
        {
            try
            {
                var filter = new InventoryReportFilter
                {
                    StockStatus = status,
                    CategoryId = categoryId,
                    BrandId = brandId
                };

                var reportData = await _inventoryService.ExportInventoryReportAsync(filter);
                var fileName = $"Full_Inventory_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(reportData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting full report");
                TempData["Error"] = "Failed to export report";
                return RedirectToAction(nameof(Reports));
            }
        }

        [HttpPost]
        public async Task<IActionResult> ReserveStock(int productId, int quantity, string reference)
        {
            try
            {
                var result = await _inventoryService.ReserveStockAsync(productId, quantity, reference);
                if (result)
                {
                    TempData["Success"] = $"Successfully reserved {quantity} units of stock";
                    return Json(new { success = true, message = "Stock reserved successfully" });
                }
                return Json(new { success = false, message = "Failed to reserve stock" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reserving stock");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ReleaseReservedStock(int productId, int quantity, string reference)
        {
            try
            {
                var result = await _inventoryService.ReleaseReservedStockAsync(productId, quantity, reference);
                if (result)
                {
                    TempData["Success"] = $"Successfully released {quantity} units of reserved stock";
                    return Json(new { success = true, message = "Reserved stock released successfully" });
                }
                return Json(new { success = false, message = "Failed to release reserved stock" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing reserved stock");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmSale(int productId, int quantity, string orderReference)
        {
            try
            {
                var result = await _inventoryService.ConfirmSaleAsync(productId, quantity, orderReference);
                if (result)
                {
                    TempData["Success"] = $"Sale confirmed for {quantity} units";
                    return Json(new { success = true, message = "Sale confirmed successfully" });
                }
                return Json(new { success = false, message = "Failed to confirm sale" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming sale");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetMovementHistory(int productId, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var movements = await _inventoryService.GetInventoryMovementHistoryAsync(productId, startDate, endDate);
                return Json(new { success = true, data = movements });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movement history");
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ValidateStock(int productId, int quantity)
        {
            try
            {
                var isValid = await _inventoryService.ValidateStockAvailabilityAsync(productId, quantity);
                return Json(new { success = true, isValid = isValid });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating stock");
                return Json(new { success = false, error = ex.Message });
            }
        }
    }
}