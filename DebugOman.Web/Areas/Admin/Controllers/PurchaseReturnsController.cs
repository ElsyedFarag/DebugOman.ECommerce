using DebugOman.Application.DTOs;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.PurchaseOrders;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static DebugOman.Web.Areas.Admin.Controllers.PurchaseOrdersController;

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
        // Return Goods
        // ========================
        public async Task<IActionResult> Create(int purchaseOrderId)
        {
            var order = await _purchaseOrderService.GetOrderWithDetailsAsync(purchaseOrderId);
            if (order == null)
                return NotFound();

            // Prepare return items (only items that have been received)
            var returnItems = order.PurchaseOrderLines
                .Where(l => l.ReceivedQuantity > 0)
                .Select(l => new ReturnItemViewModel
                {
                    ProductId = l.ProductId,
                    ProductName = l.Product?.Name,
                    ReceivedQuantity = l.ReceivedQuantity,
                    UnitCost = l.UnitCost,
                    MaxReturnQuantity = l.ReceivedQuantity,
                    QuantityToReturn = 0
                }).ToList();

            ViewBag.Order = order;
            return View(returnItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] ReturnRequest request)
        {
            if (request == null)
            {
                return Json(new { success = false, message = "No data received" });
            }

            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Json(new { success = false, message = "Please provide a return reason" });
            }

            var returnDto = new List<ReturnItemDto>();

            foreach (var item in request.Items)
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
                return Json(new { success = false, message = "Please specify at least one item to return" });
            }

            try
            {
                var purchaseReturn = await _purchaseOrderService.ReturnGoodsAsync(request.Id, returnDto, request.Reason);
                return Json(new { success = true, message = $"Goods returned successfully! Return #{purchaseReturn.Id}", redirectUrl = Url.Action("Details", new { id = request.Id }) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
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