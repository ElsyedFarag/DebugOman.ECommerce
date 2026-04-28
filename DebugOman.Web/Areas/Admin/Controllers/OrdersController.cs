using DebugOman.Application.Interfaces;
using DebugOman.Domain.Enums;
using DebugOman.Web.Areas.Admin.ViewModels.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize] // إضافة خاصية التأمين
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IProductCoreService _productService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly IAuditLogService _auditLogService; // إضافة Audit Service
        private readonly ILogger<OrdersController> _logger; // إضافة Logger

        public OrdersController(
            IOrderService orderService,
            IProductCoreService productService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IAuditLogService auditLogService, // حقن Audit Service
            ILogger<OrdersController> logger) // حقن Logger
        {
            _orderService = orderService;
            _productService = productService;
            _customerService = customerService;
            _employeeService = employeeService;
            _auditLogService = auditLogService;
            _logger = logger;
        }

        // Helper methods to get current user info
        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

        #region Orders Views

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, OrderStatus? status)
        {
            try
            {
                var orders = await _orderService.GetAllOrdersAsync(fromDate, toDate, status);

                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
                ViewBag.SelectedStatus = status;
                ViewBag.TotalSales = await _orderService.GetTotalSalesAsync(fromDate, toDate);
                ViewBag.OrdersCount = orders.Count();
                ViewBag.StatusList = Enum.GetValues(typeof(OrderStatus));
                ViewBag.StatusColors = GetStatusColors();

                // تسجيل عملية عرض قائمة الطلبات
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    null
                );

                return View(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading orders index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Order", null,
                    $"Failed to load orders list: {ex.Message}", null, null,
                    "Orders", "Index", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading orders list.";
                return View(new List<OrderDetailsViewModel>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);

                if (order == null || order.Id == 0)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Order", id.ToString(),
                        $"Order with ID {id} not found", null, null,
                        "Orders", "Details", false, "Order not found"
                    );
                    TempData["Error"] = $"Order with ID {id} not found.";
                    return NotFound();
                }

                // تسجيل عملية عرض تفاصيل الطلب
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    id.ToString()
                );

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing order details for ID {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Order", id.ToString(),
                    $"Failed to load order details: {ex.Message}", null, null,
                    "Orders", "Details", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading order details.";
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion

        #region Create Order

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                var viewModel = new CreateOrderViewModel
                {
                    OrderDate = DateTime.Now,
                    Status = OrderStatus.Draft,
                    Source = OrderSource.POS,
                    OrderItems = new List<OrderItemViewModel>()
                };

                await LoadCreateDropdowns(viewModel);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create order form");
                TempData["Error"] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateOrderViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var newOrder = await _orderService.CreateOrderAsync(viewModel);

                    // تسجيل عملية إنشاء الطلب
                    await _auditLogService.LogCreateAsync(
                        newOrder,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Order",
                        newOrder.Id.ToString()
                    );

                    TempData["Success"] = $"Order {newOrder.OrderNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = newOrder.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating order");
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Create", "Order", null,
                        $"Failed to create order: {ex.Message}",
                        JsonSerializer.Serialize(viewModel), null,
                        "Orders", "Create", false, ex.Message
                    );
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }

        #endregion

        #region Edit Order

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);

                if (order == null || order.Id == 0)
                {
                    TempData["Error"] = $"Order with ID {id} not found.";
                    return NotFound();
                }

                // فقط الطلبات في حالة Draft أو Pending يمكن تعديلها
                if (order.Status != OrderStatus.Draft && order.Status != OrderStatus.Pending)
                {
                    TempData["Error"] = "Cannot edit order with status: " + order.Status;
                    return RedirectToAction(nameof(Details), new { id });
                }

                var viewModel = new EditOrderViewModel
                {
                    Id = order.Id,
                    OrderNumber = order.OrderNumber,
                    CustomerId = order.Customer?.Id,
                    CashierId = order.Cashier?.Id,
                    OrderDate = order.OrderDate,
                    Source = order.Source,
                    Status = order.Status,
                    Discount = order.Discount,
                    Tax = order.Tax,
                    ShippingCost = order.ShippingCost,
                    Notes = order.Notes,
                    OrderItems = order.OrderLines.Select(line => new EditOrderItemViewModel
                    {
                        ProductId = line.Product?.Id ?? 0,
                        ProductName = line.ProductNameSnapshot ?? line.Product?.Name,
                        Quantity = line.Quantity,
                        UnitPrice = line.UnitPrice
                    }).ToList()
                };

                await LoadEditDropdowns(viewModel);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Order", id.ToString(),
                    $"Failed to load edit form: {ex.Message}", null, null,
                    "Orders", "Edit", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditOrderViewModel viewModel)
        {
            if (id != viewModel.Id)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Order", id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({viewModel.Id})", null, null,
                    "Orders", "Edit", false, "ID mismatch"
                );
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var oldOrder = await _orderService.GetOrderByIdAsync(id);

                    var updatedOrder = await _orderService.UpdateOrderAsync(viewModel);

                    var newOrder = await _orderService.GetOrderByIdAsync(id);

                    // تسجيل عملية تحديث الطلب
                    await _auditLogService.LogUpdateAsync(
                        oldOrder,
                        newOrder,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Order",
                        id.ToString()
                    );

                    TempData["Success"] = $"Order {updatedOrder.OrderNumber} updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating order {OrderId}", id);
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Update", "Order", id.ToString(),
                        $"Failed to update order: {ex.Message}",
                        JsonSerializer.Serialize(viewModel), null,
                        "Orders", "Edit", false, ex.Message
                    );
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadEditDropdowns(viewModel);
            return View(viewModel);
        }

        #endregion

        #region Order Status Actions

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, OrderStatus status)
        {
            try
            {
                var oldOrder = await _orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _orderService.UpdateOrderStatusAsync(id, status);

                var newOrder = await _orderService.GetOrderByIdAsync(id);

                // تسجيل عملية تغيير حالة الطلب
                await _auditLogService.LogUpdateAsync(
                    oldOrder,
                    newOrder,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    id.ToString()
                );

                TempData["Success"] = $"Order status updated to {status}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing order status for {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Order", id.ToString(),
                    $"Failed to change order status: {ex.Message}", null, null,
                    "Orders", "ChangeStatus", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitOrder(int id)
        {
            try
            {
                var oldOrder = await _orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _orderService.SubmitOrderAsync(id);

                var newOrder = await _orderService.GetOrderByIdAsync(id);

                // تسجيل عملية تقديم الطلب
                await _auditLogService.LogUpdateAsync(
                    oldOrder,
                    newOrder,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Submit", "Order", id.ToString(),
                    "Order submitted successfully", null, null,
                    "Orders", "SubmitOrder", true, null
                );

                TempData["Success"] = "Order submitted successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Submit", "Order", id.ToString(),
                    $"Failed to submit order: {ex.Message}", null, null,
                    "Orders", "SubmitOrder", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmOrder(int id)
        {
            try
            {
                var oldOrder = await _orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _orderService.ConfirmOrderAsync(id);

                var newOrder = await _orderService.GetOrderByIdAsync(id);

                // تسجيل عملية تأكيد الطلب
                await _auditLogService.LogUpdateAsync(
                    oldOrder,
                    newOrder,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    id.ToString()
                );

                TempData["Success"] = "Order confirmed successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Confirm", "Order", id.ToString(),
                    $"Failed to confirm order: {ex.Message}", null, null,
                    "Orders", "ConfirmOrder", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id, string reason)
        {
            try
            {
                var oldOrder = await _orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                var result = await _orderService.CancelOrderAsync(id, reason);

                var newOrder = await _orderService.GetOrderByIdAsync(id);

                if (result)
                {
                    // تسجيل عملية إلغاء الطلب
                    await _auditLogService.LogUpdateAsync(
                        oldOrder,
                        newOrder,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Order",
                        id.ToString()
                    );

                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Cancel", "Order", id.ToString(),
                        $"Order cancelled. Reason: {reason}", null, null,
                        "Orders", "CancelOrder", true, null
                    );

                    TempData["Success"] = "Order cancelled successfully!";
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Cancel", "Order", id.ToString(),
                    $"Failed to cancel order: {ex.Message}", null, null,
                    "Orders", "CancelOrder", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        #endregion

        #region Payment Actions

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePayment(int id, PaymentStatus paymentStatus, string? paymentMethod)
        {
            try
            {
                var oldOrder = await _orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _orderService.UpdatePaymentStatusAsync(id, paymentStatus, paymentMethod);

                var newOrder = await _orderService.GetOrderByIdAsync(id);

                // تسجيل عملية تحديث حالة الدفع
                await _auditLogService.LogUpdateAsync(
                    oldOrder,
                    newOrder,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "PaymentUpdate", "Order", id.ToString(),
                    $"Payment status updated to {paymentStatus}. Method: {paymentMethod ?? "N/A"}", null, null,
                    "Orders", "UpdatePayment", true, null
                );

                TempData["Success"] = $"Payment status updated to {paymentStatus}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating payment status for order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "PaymentUpdate", "Order", id.ToString(),
                    $"Failed to update payment status: {ex.Message}", null, null,
                    "Orders", "UpdatePayment", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        #endregion

        #region Delete Order

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                if (order == null || order.Id == 0)
                {
                    TempData["Error"] = "Order not found.";
                    return NotFound();
                }

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for order {OrderId}", id);
                TempData["Error"] = "An error occurred.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                if (order == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "Order", id.ToString(),
                        $"Attempted to delete non-existent order with ID {id}", null, null,
                        "Orders", "DeleteConfirmed", false, "Order not found"
                    );
                    TempData["Error"] = $"Order with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // تسجيل عملية حذف الطلب (Soft Delete)
                await _auditLogService.LogDeleteAsync(
                    order,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    id.ToString()
                );

                var result = await _orderService.DeleteOrderAsync(id);

                if (result)
                {
                    TempData["Success"] = $"Order {order?.OrderNumber} deleted successfully!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "Order", id.ToString(),
                    $"Failed to delete order: {ex.Message}", null, null,
                    "Orders", "DeleteConfirmed", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        #endregion

        #region Invoice

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateInvoice(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                if (order == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                var invoice = await _orderService.GenerateInvoiceFromOrderAsync(id);

                // تسجيل عملية إنشاء فاتورة من طلب
                await _auditLogService.LogCreateAsync(
                    invoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    invoice.Id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "GenerateInvoice", "Order", id.ToString(),
                    $"Invoice {invoice.InvoiceNumber} generated from order {order.OrderNumber}", null, null,
                    "Orders", "GenerateInvoice", true, null
                );

                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} generated successfully!";
                return RedirectToAction("Details", "Invoices", new { area = "Admin", id = invoice.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating invoice for order {OrderId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "GenerateInvoice", "Order", id.ToString(),
                    $"Failed to generate invoice: {ex.Message}", null, null,
                    "Orders", "GenerateInvoice", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        #endregion

        #region Export & Statistics

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                // تسجيل عملية التصدير
                await _auditLogService.LogExportAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Order",
                    "CSV"
                );

                var excelData = await _orderService.ExportOrdersToExcelAsync(fromDate, toDate);
                TempData["Success"] = "Orders exported successfully!";
                return File(excelData, "text/csv", $"Orders_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting orders");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Export", "Order", null,
                    $"Failed to export orders: {ex.Message}", null, null,
                    "Orders", "Export", false, ex.Message
                );
                TempData["Error"] = "Failed to export orders.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Statistics()
        {
            try
            {
                var totalSales = await _orderService.GetTotalSalesAsync();
                var ordersCount = await _orderService.GetOrdersCountAsync();
                var ordersByStatus = await _orderService.GetOrdersByStatusAsync();
                var dailySales = await _orderService.GetDailySalesAsync(30);

                ViewBag.TotalSales = totalSales;
                ViewBag.OrdersCount = ordersCount;
                ViewBag.AverageOrderValue = ordersCount > 0 ? totalSales / ordersCount : 0;
                ViewBag.OrdersByStatus = ordersByStatus;
                ViewBag.DailySales = dailySales;

                // تسجيل عملية عرض الإحصائيات
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "OrderStatistics",
                    null
                );

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading order statistics");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "OrderStatistics", null,
                    $"Failed to load statistics: {ex.Message}", null, null,
                    "Orders", "Statistics", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading statistics.";
                return View();
            }
        }

        #endregion

        #region AJAX Actions

        [HttpGet]
        public async Task<IActionResult> GetStatusHistory(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                if (order == null)
                    return Json(new { success = false });

                return Json(new
                {
                    success = true,
                    currentStatus = order.Status.ToString(),
                    orderDate = order.OrderDate,
                    shippedDate = order.ShippedDate,
                    deliveredDate = order.DeliveredDate
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting status history for order {OrderId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            try
            {
                var product = await _productService.GetByIdAsync(productId);
                if (product == null)
                    return Json(new { success = false });

                return Json(new { success = true, price = product.Price, name = product.Name });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product price for {ProductId}", productId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region Private Helpers

        private async Task LoadCreateDropdowns(CreateOrderViewModel viewModel)
        {
            try
            {
                var customers = await _customerService.GetCustomersSelectList();
                viewModel.Customers = customers.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.FullName,
                    Selected = c.Id == viewModel.CustomerId
                }).ToList();
                viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

                var products = await _productService.GetAllAsync();

                viewModel.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} - {p.Price:F3} OMR",
                    Selected = false
                }).ToList();

                var productPricesDict = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
                ViewBag.ProductPrices = productPricesDict;

                var cashiers = await _employeeService.GetActiveEmployeesAsync();
                viewModel.Cashiers = cashiers.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.FullName,
                    Selected = c.Id == viewModel.CashierId
                }).ToList();
                viewModel.Cashiers.Insert(0, new SelectListItem { Value = "", Text = "-- Select Cashier --" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create dropdowns");
                throw;
            }
        }

        private async Task LoadEditDropdowns(EditOrderViewModel viewModel)
        {
            try
            {
                var customers = await _customerService.GetCustomersSelectList();
                viewModel.Customers = customers.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.FullName,
                    Selected = c.Id == viewModel.CustomerId
                }).ToList();
                viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

                var products = await _productService.GetAllAsync();

                var productIdsInOrder = viewModel.OrderItems.Select(x => x.ProductId).ToHashSet();

                viewModel.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} - {p.Price:F3} OMR",
                    Selected = productIdsInOrder.Contains(p.Id)
                }).ToList();

                var productPricesDict = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
                ViewBag.ProductPrices = productPricesDict;
                viewModel.ProductPrices = productPricesDict;

                var cashiers = await _employeeService.GetActiveEmployeesAsync();
                viewModel.Cashiers = cashiers.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.FullName,
                    Selected = c.Id == viewModel.CashierId
                }).ToList();
                viewModel.Cashiers.Insert(0, new SelectListItem { Value = "", Text = "-- Select Cashier --" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit dropdowns");
                throw;
            }
        }

        private Dictionary<OrderStatus, string> GetStatusColors()
        {
            return new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Draft, "secondary" },
                { OrderStatus.Pending, "warning" },
                { OrderStatus.Confirmed, "info" },
                { OrderStatus.Processing, "primary" },
                { OrderStatus.ReadyToShip, "dark" },
                { OrderStatus.Shipped, "info" },
                { OrderStatus.Delivered, "success" },
                { OrderStatus.Completed, "success" },
                { OrderStatus.Cancelled, "danger" }
            };
        }

        #endregion
    }
}