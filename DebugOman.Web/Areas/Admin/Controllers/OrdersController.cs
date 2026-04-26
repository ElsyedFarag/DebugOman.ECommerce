using DebugOman.Application.Interfaces;
using DebugOman.Domain.Enums;
using DebugOman.Web.Areas.Admin.ViewModels.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IProductCoreService _productService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly IAuditLogService _auditLogService;
        public OrdersController(
            IOrderService orderService,
            IProductCoreService productService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IAuditLogService auditLogService)
        {
            _orderService = orderService;
            _productService = productService;
            _customerService = customerService;
            _employeeService = employeeService;
            _auditLogService = auditLogService;
        }

        private async Task<(string userId, string userName)> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
            var userName = User.Identity?.Name ?? "System";
            return (userId, userName);
        }

        // ========================
        // Orders Views
        // ========================

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, OrderStatus? status)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var orders = await _orderService.GetAllOrdersAsync(fromDate, toDate, status);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.TotalSales = await _orderService.GetTotalSalesAsync(fromDate, toDate);
            ViewBag.OrdersCount = orders.Count();
            ViewBag.StatusList = Enum.GetValues(typeof(OrderStatus));
            ViewBag.StatusColors = GetStatusColors();

            await _auditLogService.LogViewAsync(userId, userName, "Orders", null);

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var order = await _orderService.GetOrderByIdAsync(id);

            if (order == null || order.Id == 0)
                return NotFound();

            var lines = await _orderService.GetOrderLinesAsync(id);
            ViewBag.OrderLines = lines;
            ViewBag.StatusColors = GetStatusColors();
            ViewBag.AllowedStatusTransitions = GetAllowedTransitions(order.Status);

            await _auditLogService.LogViewAsync(userId, userName, "Order", id.ToString());

            return View(order);
        }

        // ========================
        // Create Order
        // ========================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new CreateOrderViewModel
            {
                OrderDate = DateTime.Now,
                Source = OrderSource.POS,
                OrderItems = new List<OrderItemViewModel>()
            };

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateOrderViewModel viewModel)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            ModelState.Remove("Customers");
            ModelState.Remove("Cashiers");
            ModelState.Remove("Products");

            if (ModelState.IsValid)
            {
                try
                {
                    if (viewModel.OrderItems == null || !viewModel.OrderItems.Any() ||
                        viewModel.OrderItems.All(x => x.ProductId == 0))
                    {
                        ModelState.AddModelError("", "At least one product is required");
                        await LoadCreateDropdowns(viewModel);
                        return View(viewModel);
                    }

                    var validItems = viewModel.OrderItems.Where(x => x.ProductId > 0 && x.Quantity > 0).ToList();
                    if (!validItems.Any())
                    {
                        ModelState.AddModelError("", "Please add at least one valid product");
                        await LoadCreateDropdowns(viewModel);
                        return View(viewModel);
                    }

                    var newOrder = await _orderService.CreateOrderFromViewModelAsync(viewModel);

                    await _auditLogService.LogCreateAsync(newOrder, userId, userName, "Order", newOrder.Id.ToString());

                    TempData["Success"] = $"Order {newOrder.OrderNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = newOrder.Id });
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Create", "Order", null,
                        "Failed to create order", null, null, "Orders", "Create", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }

        // ========================
        // Order Status Actions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, OrderStatus status)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.UpdateOrderStatusAsync(id, status);

                await _auditLogService.LogAsync(userId, userName, "StatusChange", "Order", id.ToString(),
                    $"Order status changed to {status}", null, null, "Orders", "ChangeStatus", true, null);

                TempData["Success"] = $"Order status updated to {status}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "StatusChange", "Order", id.ToString(),
                    "Failed to change status", null, null, "Orders", "ChangeStatus", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitOrder(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.SubmitOrderAsync(id);
                await _auditLogService.LogAsync(userId, userName, "Submit", "Order", id.ToString(),
                    $"Order {order.OrderNumber} submitted", null, null, "Orders", "SubmitOrder", true, null);
                TempData["Success"] = "Order submitted successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmOrder(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.ConfirmOrderAsync(id);
                await _auditLogService.LogAsync(userId, userName, "Confirm", "Order", id.ToString(),
                    $"Order {order.OrderNumber} confirmed", null, null, "Orders", "ConfirmOrder", true, null);
                TempData["Success"] = "Order confirmed successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Cancel Order
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var result = await _orderService.CancelOrderAsync(id, reason);
                if (result)
                {
                    await _auditLogService.LogAsync(userId, userName, "Cancel", "Order", id.ToString(),
                        $"Order cancelled. Reason: {reason}", null, null, "Orders", "CancelOrder", true, null);
                    TempData["Success"] = "Order cancelled successfully!";
                }
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Update Payment
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePayment(int id, PaymentStatus paymentStatus, string? paymentMethod)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.UpdatePaymentStatusAsync(id, paymentStatus, paymentMethod);

                await _auditLogService.LogAsync(userId, userName, "UpdatePayment", "Order", id.ToString(),
                    $"Payment status changed to {paymentStatus}", null, null, "Orders", "UpdatePayment", true, null);

                TempData["Success"] = $"Payment status updated to {paymentStatus}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Delete Order
        // ========================

        public async Task<IActionResult> Delete(int id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null || order.Id == 0)
                return NotFound();

            return View(order);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                var result = await _orderService.DeleteOrderAsync(id);

                if (result)
                {
                    await _auditLogService.LogDeleteAsync(order, userId, userName, "Order", id.ToString());
                    TempData["Success"] = $"Order {order?.OrderNumber} deleted successfully!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Generate Invoice
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateInvoice(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var invoice = await _orderService.GenerateInvoiceFromOrderAsync(id);

                await _auditLogService.LogAsync(userId, userName, "GenerateInvoice", "Order", id.ToString(),
                    $"Invoice {invoice.InvoiceNumber} generated", null, null, "Orders", "GenerateInvoice", true, null);

                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} generated successfully!";
                return RedirectToAction("Details", "Invoices", new { area = "Admin", id = invoice.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Export & Statistics
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var excelData = await _orderService.ExportOrdersToExcelAsync(fromDate, toDate);
            await _auditLogService.LogExportAsync(userId, userName, "Orders", "CSV");
            return File(excelData, "text/csv", $"Orders_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> Statistics()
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

            return View();
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetStatusHistory(int id)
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

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);
            if (product == null)
                return Json(new { success = false });

            return Json(new { success = true, price = product.Price, name = product.Name });
        }

        // ========================
        // Private Helpers
        // ========================

        private async Task LoadCreateDropdowns(CreateOrderViewModel viewModel)
        {
            var customers = await _customerService.GetCategoriesSelectList();
            viewModel.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == viewModel.CustomerId
            }).ToList();
            viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

            var products = await _productService.GetAllAsync();

            // إنشاء قائمة المنتجات مع تخزين السعر بشكل منفصل
            viewModel.Products = products.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} - {p.Price:F3} OMR",  // استخدام تنسيق ثابت بدون رمز العملة
                Selected = false
            }).ToList();

            // تخزين أسعار المنتجات في ViewBag لاستخدامها في JavaScript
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

        private List<OrderStatus> GetAllowedTransitions(OrderStatus currentStatus)
        {
            return currentStatus switch
            {
                OrderStatus.Draft => new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Cancelled },
                OrderStatus.Pending => new List<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled },
                OrderStatus.Confirmed => new List<OrderStatus> { OrderStatus.Processing, OrderStatus.Cancelled },
                OrderStatus.Processing => new List<OrderStatus> { OrderStatus.ReadyToShip, OrderStatus.Cancelled },
                OrderStatus.ReadyToShip => new List<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled },
                OrderStatus.Shipped => new List<OrderStatus> { OrderStatus.Delivered, OrderStatus.Cancelled },
                OrderStatus.Delivered => new List<OrderStatus> { OrderStatus.Completed, OrderStatus.Cancelled },
                _ => new List<OrderStatus>()
            };
        }
    }
}