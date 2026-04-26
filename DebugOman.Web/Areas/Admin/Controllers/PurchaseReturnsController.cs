using DebugOman.Application.DTOs;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.PurchaseOrders;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PurchaseReturnsController : Controller
    {
        private readonly IPurchaseReturnService _purchaseReturnService;
        private readonly IPurchaseOrderService _purchaseOrderService;
        private readonly ISupplierService _supplierService;

        public PurchaseReturnsController(
            IPurchaseReturnService purchaseReturnService,
            IPurchaseOrderService purchaseOrderService,
            ISupplierService supplierService)
        {
            _purchaseReturnService = purchaseReturnService;
            _purchaseOrderService = purchaseOrderService;
            _supplierService = supplierService;
        }

        // ========================
        // Index - List all returns
        // ========================
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? supplierId)
        {
            IEnumerable<PurchaseReturn> returns;

            if (fromDate.HasValue && toDate.HasValue)
            {
                returns = await _purchaseReturnService.GetReturnsByDateRangeAsync(fromDate.Value, toDate.Value);
            }
            else if (supplierId.HasValue)
            {
                returns = await _purchaseReturnService.GetReturnsBySupplierAsync(supplierId.Value);
            }
            else
            {
                returns = await _purchaseReturnService.GetAllAsync();
            }

            var suppliers = await _supplierService.GetAllAsync();
            ViewBag.Suppliers = new SelectList(suppliers, "Id", "Name", supplierId);
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.TotalReturnValue = await _purchaseReturnService.GetTotalReturnValueAsync(fromDate, toDate);

            return View(returns);
        }

        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(int id)
        {
            var purchaseReturn = await _purchaseReturnService.GetReturnWithDetailsAsync(id);
            if (purchaseReturn == null)
                return NotFound();

            return View(purchaseReturn);
        }

        // ========================
        // Create Return (from Purchase Order)
        // ========================
        public async Task<IActionResult> Create(int purchaseOrderId)
        {
            var purchaseOrder = await _purchaseOrderService.GetOrderWithDetailsAsync(purchaseOrderId);
            if (purchaseOrder == null)
                return NotFound();

            // Get available items for return
            var returnItems = new List<ReturnItemViewModel>();

            foreach (var line in purchaseOrder.PurchaseOrderLines.Where(l => l.ReceivedQuantity > 0))
            {
                var availableQuantity = await _purchaseReturnService.GetAvailableReturnQuantityAsync(purchaseOrderId, line.ProductId);

                if (availableQuantity > 0)
                {
                    returnItems.Add(new ReturnItemViewModel
                    {
                        ProductId = line.ProductId,
                        ProductName = line.Product?.Name,
                        ReceivedQuantity = line.ReceivedQuantity,
                        UnitCost = line.UnitCost,
                        MaxReturnQuantity = (int)availableQuantity,
                        QuantityToReturn = 0
                    });
                }
            }

            if (!returnItems.Any())
            {
                TempData["Error"] = "No items available for return";
                return RedirectToAction("Details", "PurchaseOrders", new { id = purchaseOrderId });
            }

            ViewBag.PurchaseOrder = purchaseOrder;
            return View(returnItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int purchaseOrderId, List<ReturnItemViewModel> items, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                ModelState.AddModelError("", "Please provide a return reason");
                ViewBag.PurchaseOrder = await _purchaseOrderService.GetOrderWithDetailsAsync(purchaseOrderId);
                return View(items);
            }

            var returnDto = new List<ReturnItemDto>();

            foreach (var item in items)
            {
                if (item.QuantityToReturn > 0)
                {
                    returnDto.Add(new ReturnItemDto
                    {
                        ProductId = item.ProductId,
                        Quantity = item.QuantityToReturn,
                        UnitCost = item.UnitCost
                    });
                }
            }

            if (!returnDto.Any())
            {
                TempData["Error"] = "Please specify at least one item to return";
                ViewBag.PurchaseOrder = await _purchaseOrderService.GetOrderWithDetailsAsync(purchaseOrderId);
                return View(items);
            }

            try
            {
                var purchaseReturn = await _purchaseReturnService.CreateReturnAsync(purchaseOrderId, returnDto, reason);
                TempData["Success"] = $"Return #{purchaseReturn.Id} created successfully!";
                return RedirectToAction(nameof(Details), new { id = purchaseReturn.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                ViewBag.PurchaseOrder = await _purchaseOrderService.GetOrderWithDetailsAsync(purchaseOrderId);
                return View(items);
            }
        }

        // ========================
        // Delete Return
        // ========================
        public async Task<IActionResult> Delete(int id)
        {
            var purchaseReturn = await _purchaseReturnService.GetReturnWithDetailsAsync(id);
            if (purchaseReturn == null)
                return NotFound();

            return View(purchaseReturn);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _purchaseReturnService.DeleteReturnAsync(id);
                TempData["Success"] = "Return deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Reports
        // ========================
        public async Task<IActionResult> Reports(DateTime? fromDate, DateTime? toDate)
        {
            var totalValue = await _purchaseReturnService.GetTotalReturnValueAsync(fromDate, toDate);
            var bySupplier = await _purchaseReturnService.GetReturnValueBySupplierAsync(fromDate, toDate);
            var byReason = await _purchaseReturnService.GetReturnReasonsStatisticsAsync();
            var monthlyStats = await _purchaseReturnService.GetMonthlyReturnsCountAsync(DateTime.Now.Year);

            ViewBag.TotalValue = totalValue;
            ViewBag.BySupplier = bySupplier;
            ViewBag.ByReason = byReason;
            ViewBag.MonthlyStats = monthlyStats;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            return View();
        }

        // ========================
        // Export
        // ========================
        [HttpPost]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var excelData = await _purchaseReturnService.ExportReturnsToExcelAsync(fromDate, toDate);
            return File(excelData, "text/csv", $"Returns_{DateTime.Now:yyyyMMdd}.csv");
        }

        // ========================
        // AJAX Actions
        // ========================
        [HttpGet]
        public async Task<IActionResult> GetAvailableQuantity(int purchaseOrderId, int productId)
        {
            var quantity = await _purchaseReturnService.GetAvailableReturnQuantityAsync(purchaseOrderId, productId);
            return Json(new { success = true, availableQuantity = quantity });
        }
    }
}