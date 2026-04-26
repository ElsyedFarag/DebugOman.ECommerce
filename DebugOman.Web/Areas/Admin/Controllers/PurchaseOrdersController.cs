using DebugOman.Application.DTOs;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PurchaseOrdersController : Controller
    {
        private readonly IPurchaseOrderService _purchaseOrderService;
        private readonly ISupplierService _supplierService;
        private readonly IProductCoreService _productService;

        public PurchaseOrdersController(
            IPurchaseOrderService purchaseOrderService,
            ISupplierService supplierService,
            IProductCoreService productService)
        {
            _purchaseOrderService = purchaseOrderService;
            _supplierService = supplierService;
            _productService = productService;
        }

        // ========================
        // Index - List all orders
        // ========================
        public async Task<IActionResult> Index(
            string? status = null,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            IEnumerable<PurchaseOrder> orders;

            bool hasDateFilter = fromDate.HasValue || toDate.HasValue;
            bool hasSearch = !string.IsNullOrWhiteSpace(search);
            bool hasStatus = Enum.TryParse<PurchaseOrderStatus>(status, out var statusEnum);

            // 🔥 1. لو فيه Filters متعددة → استخدم Combined Search
            if (hasSearch || hasDateFilter)
            {
                orders = await _purchaseOrderService.SearchOrdersAsync(search, fromDate, toDate);
            }
            // 🔥 2. فلترة حسب الحالة فقط
            else if (hasStatus)
            {
                orders = await _purchaseOrderService.GetOrdersByStatusAsync(statusEnum);
            }
            // 🔥 3. كل البيانات
            else
            {
                orders = await _purchaseOrderService.GetAllAsync();
            }

            // =====================
            // ViewBag (Clean Version)
            // =====================
            ViewBag.StatusFilter = status;
            ViewBag.SearchTerm = search;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;

            ViewBag.StatusOptions = Enum.GetValues(typeof(PurchaseOrderStatus))
                .Cast<PurchaseOrderStatus>()
                .Select(s => new SelectListItem
                {
                    Value = s.ToString(),
                    Text = s.ToString(),
                    Selected = status == s.ToString()
                });

            return View(orders);
        }
        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(int id)
        {
            var order = await _purchaseOrderService.GetOrderWithDetailsAsync(id);
            if (order == null)
                return NotFound();

            var receiveNotes = await _purchaseOrderService.GetReceiveNotesByOrderAsync(id);
            var returns = await _purchaseOrderService.GetReturnsByOrderAsync(id);

            ViewBag.ReceiveNotes = receiveNotes;
            ViewBag.Returns = returns;
            ViewBag.CanReceive = await _purchaseOrderService.CanReceiveGoodsAsync(id);

            return View(order);
        }

        // ========================
        // Create
        // ========================
        public async Task<IActionResult> Create()
        {
            await LoadSelectLists();
            return View(new PurchaseOrder
            {
                OrderDate = DateTime.UtcNow,
                ExpectedDeliveryDate = DateTime.UtcNow.AddDays(7),
                PurchaseOrderLines = new List<PurchaseOrderLine>()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PurchaseOrder order, List<OrderLineItem> items)
        {
            if (items == null || !items.Any())
            {
                ModelState.AddModelError("", "Please add at least one item to the order");
                await LoadSelectLists(order.SupplierId);
                return View(order);
            }

            // Build order lines
            order.PurchaseOrderLines = new List<PurchaseOrderLine>();
            foreach (var item in items)
            {
                if (item.Quantity > 0 && item.UnitCost > 0)
                {
                    order.PurchaseOrderLines.Add(new PurchaseOrderLine
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitCost = item.UnitCost,
                        TotalCost = item.Quantity * item.UnitCost,
                        ReceivedQuantity = 0
                    });
                }
            }

            if (!order.PurchaseOrderLines.Any())
            {
                ModelState.AddModelError("", "Please add valid items to the order");
                await LoadSelectLists(order.SupplierId);
                return View(order);
            }

            try
            {
                var createdOrder = await _purchaseOrderService.CreateAsync(order);
                TempData["Success"] = $"Purchase Order {createdOrder.PONumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = createdOrder.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadSelectLists(order.SupplierId);
                return View(order);
            }
        }

        // ========================
        // Edit
        // ========================
        public async Task<IActionResult> Edit(int id)
        {
            var order = await _purchaseOrderService.GetOrderWithDetailsAsync(id);
            if (order == null)
                return NotFound();

            if (order.Status != PurchaseOrderStatus.Draft)
            {
                TempData["Error"] = "Only draft orders can be edited";
                return RedirectToAction(nameof(Details), new { id });
            }

            await LoadSelectLists(order.SupplierId);
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PurchaseOrder order)
        {
            if (id != order.Id)
                return NotFound();

            try
            {
                await _purchaseOrderService.UpdateAsync(order);
                TempData["Success"] = "Purchase Order updated successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadSelectLists(order.SupplierId);
                return View(order);
            }
        }

        // ========================
        // Delete
        // ========================
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _purchaseOrderService.GetOrderWithDetailsAsync(id);
            if (order == null)
                return NotFound();

            return View(order);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _purchaseOrderService.DeleteAsync(id);
                TempData["Success"] = "Purchase Order deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Submit Order
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int id)
        {
            try
            {
                var order = await _purchaseOrderService.SubmitOrderAsync(id);
                TempData["Success"] = $"Purchase Order {order.PONumber} submitted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ========================
        // Cancel Order
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Please provide a cancellation reason";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var order = await _purchaseOrderService.CancelOrderAsync(id, reason);
                TempData["Success"] = $"Purchase Order {order.PONumber} cancelled successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ========================
        // Receive Goods
        // ========================
        public async Task<IActionResult> Receive(int id)
        {
            var order = await _purchaseOrderService.GetOrderWithDetailsAsync(id);
            if (order == null)
                return NotFound();

            if (!await _purchaseOrderService.CanReceiveGoodsAsync(id))
            {
                TempData["Error"] = "This order cannot receive goods at this time";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Prepare receive items
            var receiveItems = order.PurchaseOrderLines
                .Where(l => l.ReceivedQuantity < l.Quantity)
                .Select(l => new ReceiveItemViewModel
                {
                    ProductId = l.ProductId,
                    ProductName = l.Product?.Name,
                    OrderedQuantity = l.Quantity,
                    ReceivedSoFar = l.ReceivedQuantity,
                    RemainingQuantity = l.Quantity - l.ReceivedQuantity,
                    UnitCost = l.UnitCost,
                    QuantityToReceive = l.Quantity - l.ReceivedQuantity
                }).ToList();

            ViewBag.Order = order;
            return View(receiveItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Receive(int id, List<ReceiveItemViewModel> items)
        {
            var receiveDto = new List<ReceiveItemDto>();

            foreach (var item in items)
            {
                if (item.QuantityToReceive > 0)
                {
                    receiveDto.Add(new ReceiveItemDto
                    {
                        ProductId = item.ProductId,
                        Quantity = item.QuantityToReceive,
                        UnitCost = item.UnitCost
                    });
                }
            }

            if (!receiveDto.Any())
            {
                TempData["Error"] = "Please specify at least one item to receive";
                return RedirectToAction(nameof(Receive), new { id });
            }

            try
            {
                var receiveNote = await _purchaseOrderService.ReceiveGoodsAsync(id, receiveDto, User.Identity?.Name ?? "System");
                TempData["Success"] = $"Goods received successfully! Receive Note #{receiveNote.Id}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Admin/PurchaseOrders/ReceiveNoteDetails
        public async Task<IActionResult> ReceiveNoteDetails(int id, bool print = false)
        {
            var receiveNote = await _purchaseOrderService.GetReceiveNoteByIdAsync(id);
            if (receiveNote == null || receiveNote.Id == 0)
                return NotFound();

            if (print)
            {
                return View("PrintReceiveNote", receiveNote);
            }

            return View(receiveNote);
        }

        // GET: Admin/PurchaseOrders/PrintReceiveNote
        public async Task<IActionResult> PrintReceiveNote(int id)
        {
            var receiveNote = await _purchaseOrderService.GetReceiveNoteByIdAsync(id);
            if (receiveNote == null || receiveNote.Id == 0)
                return NotFound();

            return View(receiveNote);
        }
        // ========================
        // Return Goods
        // ========================
        public async Task<IActionResult> Return(int id)
        {
            var order = await _purchaseOrderService.GetOrderWithDetailsAsync(id);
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
        public async Task<IActionResult> Return(int id, List<ReturnItemViewModel> items, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Please provide a return reason";
                return RedirectToAction(nameof(Return), new { id });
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
                return RedirectToAction(nameof(Return), new { id });
            }

            try
            {
                var purchaseReturn = await _purchaseOrderService.ReturnGoodsAsync(id, returnDto, reason);
                TempData["Success"] = $"Goods returned successfully! Return #{purchaseReturn.Id}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ========================
        // AJAX Actions
        // ========================
        [HttpGet]
        public async Task<IActionResult> GetProductDetails(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);
            if (product == null)
                return Json(new { success = false });

            return Json(new
            {
                success = true,
                name = product.Name,
                sku = product.Sku,
                price = product.Price
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetSupplierProducts(int supplierId)
        {
            var products = await _productService.GetAllAsync();
            // You can filter by supplier if you have ProductSupplier relationship
            return Json(products.Select(p => new { id = p.Id, name = p.Name, sku = p.Sku }));
        }

        // ========================
        // Reports
        // ========================
        public async Task<IActionResult> Reports(DateTime? fromDate, DateTime? toDate)
        {
            var totalValue = await _purchaseOrderService.GetTotalPurchaseValueAsync(fromDate, toDate);
            var statusStats = await _purchaseOrderService.GetOrderStatusStatisticsAsync();
            var monthlyStats = await _purchaseOrderService.GetMonthlyOrderCountAsync(DateTime.Now.Year);

            ViewBag.TotalValue = totalValue;
            ViewBag.StatusStats = statusStats;
            ViewBag.MonthlyStats = monthlyStats;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            return View();
        }

        // ========================
        // Helper Methods
        // ========================
        private async Task LoadSelectLists(int? selectedSupplierId = null)
        {
            var suppliers = await _supplierService.GetActiveSuppliersAsync();
            var products = await _productService.GetAllAsync();

            ViewBag.SupplierId = new SelectList(suppliers, "Id", "Name", selectedSupplierId);
            ViewBag.Products = new SelectList(products, "Id", "Name");
        }
    }

    // ViewModels
    public class OrderLineItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    public class ReceiveItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int OrderedQuantity { get; set; }
        public int ReceivedSoFar { get; set; }
        public int RemainingQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public int QuantityToReceive { get; set; }
    }

    public class ReturnItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int ReceivedQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public int MaxReturnQuantity { get; set; }
        public int QuantityToReturn { get; set; }
    }
}