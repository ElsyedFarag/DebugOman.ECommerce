using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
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

            await _auditLogService.LogViewAsync(userId, userName, "Order", id.ToString());

            return View(order);
        }

        // GET: Create Order with ViewModel
        public async Task<IActionResult> Create()
        {
            var viewModel = new CreateOrderViewModel
            {
                OrderDate = DateTime.Now,
                Source = OrderSource.POS,
                OrderItems = new List<OrderItemViewModel>()
            };

            // Load dropdown lists
            await LoadDropdownLists(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateOrderViewModel viewModel)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (ModelState.IsValid)
            {
                try
                {
                    // Convert ViewModel to Order entity
                    var order = new Order
                    {
                        Source = viewModel.Source,
                        CustomerId = viewModel.CustomerId,
                        CashierId = viewModel.CashierId,
                        OrderDate = viewModel.OrderDate,
                        Discount = viewModel.Discount,
                        ShippingCost = viewModel.ShippingCost,
                        Tax = viewModel.Tax,
                        SubTotal = viewModel.SubTotal,
                        TotalAmount = viewModel.TotalAmount,
                        Notes = viewModel.Notes,
                        Status = OrderStatus.Pending,
                        PaymentStatus = PaymentStatus.Pending
                    };

                    // Convert OrderItems to OrderLine list
                    var orderLines = viewModel.OrderItems.Select(item => new OrderLine
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = item.TotalPrice
                    }).ToList();

                    // Verify we have items
                    if (!orderLines.Any())
                    {
                        ModelState.AddModelError("", "At least one product is required");
                        await LoadDropdownLists(viewModel);
                        return View(viewModel);
                    }

                    var newOrder = await _orderService.CreateOrderAsync(order, orderLines, order.CashierId);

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

            // Reload dropdown lists on error
            await LoadDropdownLists(viewModel);

            return View(viewModel);
        }
        // GET: Edit Order
        public async Task<IActionResult> Edit(int id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null || order.Id == 0)
                return NotFound();

            var viewModel = new EditOrderViewModel
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                OrderDate = order.OrderDate,
                Source = order.Source,
                CustomerId = order.CustomerId,
                CashierName = order.Cashier?.FullName ?? "N/A",
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                PaymentMethod = order.PaymentMethod,
                SubTotal = order.SubTotal,
                Discount = order.Discount,
                Tax = order.Tax,
                ShippingCost = order.ShippingCost,
                TotalAmount = order.TotalAmount,
                AppliedCommissionRate = order.AppliedCommissionRate,
                CashierCommission = order.CashierCommission,
                Notes = order.Notes
            };

            // Load customers dropdown
            var customers = await _customerService.GetAllAsync();
            viewModel.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == order.CustomerId
            }).ToList();
            viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

            ViewBag.StatusList = Enum.GetValues(typeof(OrderStatus));
            ViewBag.PaymentStatusList = Enum.GetValues(typeof(PaymentStatus));

            return View(viewModel);
        }

        // POST: Edit Order
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditOrderViewModel viewModel)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (id != viewModel.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Get old order for audit
                    var oldOrder = await _orderService.GetOrderByIdAsync(id);

                    // Create order entity from viewModel
                    var order = new Order
                    {
                        Id = viewModel.Id,
                        OrderNumber = viewModel.OrderNumber,
                        OrderDate = viewModel.OrderDate,
                        Source = viewModel.Source,
                        CustomerId = viewModel.CustomerId,
                        Status = viewModel.Status,
                        PaymentStatus = viewModel.PaymentStatus,
                        PaymentMethod = viewModel.PaymentMethod,
                        SubTotal = viewModel.SubTotal,
                        Discount = viewModel.Discount,
                        Tax = viewModel.Tax,
                        ShippingCost = viewModel.ShippingCost,
                        TotalAmount = viewModel.TotalAmount,
                        AppliedCommissionRate = viewModel.AppliedCommissionRate,
                        CashierCommission = viewModel.CashierCommission,
                        Notes = viewModel.Notes,
                        UpdatedAt = DateTime.UtcNow
                    };

                    var updatedOrder = await _orderService.UpdateOrderAsync(order);

                    // Log the update
                    await _auditLogService.LogUpdateAsync(oldOrder, updatedOrder, userId, userName, "Order", id.ToString());

                    TempData["Success"] = $"Order {updatedOrder.OrderNumber} updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Update", "Order", id.ToString(),
                        "Failed to update order", null, null, "Orders", "Edit", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            // Reload dropdowns on error
            var customers = await _customerService.GetAllAsync();
            viewModel.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == viewModel.CustomerId
            }).ToList();
            viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

            ViewBag.StatusList = Enum.GetValues(typeof(OrderStatus));
            ViewBag.PaymentStatusList = Enum.GetValues(typeof(PaymentStatus));

            return View(viewModel);
        }

        // ========================
        // Order Actions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.UpdateOrderStatusAsync(id, status);

                await _auditLogService.LogAsync(userId, userName, "Update", "Order", id.ToString(),
                    $"Order status changed to {status}", null, null, "Orders", "UpdateStatus", true, null);

                return Json(new { success = true, status = status.ToString() });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Update", "Order", id.ToString(),
                    "Failed to update status", null, null, "Orders", "UpdateStatus", false, ex.Message);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePayment(int id, PaymentStatus paymentStatus)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _orderService.UpdatePaymentStatusAsync(id, paymentStatus);

                await _auditLogService.LogAsync(userId, userName, "Update", "Order", id.ToString(),
                    $"Payment status changed to {paymentStatus}", null, null, "Orders", "UpdatePayment", true, null);

                return Json(new { success = true, paymentStatus = paymentStatus.ToString() });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Update", "Order", id.ToString(),
                    "Failed to update payment", null, null, "Orders", "UpdatePayment", false, ex.Message);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var result = await _orderService.CancelOrderAsync(id, reason);

                if (result)
                {
                    await _auditLogService.LogAsync(userId, userName, "Cancel", "Order", id.ToString(),
                        $"Order cancelled. Reason: {reason}", null, null, "Orders", "Cancel", true, null);

                    TempData["Success"] = "Order cancelled successfully!";
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Cancel", "Order", id.ToString(),
                    "Failed to cancel order", null, null, "Orders", "Cancel", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Invoice & Export
        // ========================

        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null || order.Id == 0)
                return NotFound();

            var lines = await _orderService.GetOrderLinesAsync(id);
            ViewBag.OrderLines = lines;

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadInvoice(int id)
        {
            var pdf = await _orderService.GenerateInvoicePdfAsync(id);
            var order = await _orderService.GetOrderByIdAsync(id);

            return File(pdf, "application/pdf", $"Invoice_{order?.OrderNumber}.pdf");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var excelData = await _orderService.ExportOrdersToExcelAsync(fromDate, toDate);

            await _auditLogService.LogExportAsync(userId, userName, "Orders", "CSV");

            return File(excelData, "text/csv", $"Orders_{DateTime.Now:yyyyMMdd}.csv");
        }

        // ========================
        // Statistics
        // ========================

        public async Task<IActionResult> Statistics()
        {
            var totalSales = await _orderService.GetTotalSalesAsync();
            var ordersCount = await _orderService.GetOrdersCountAsync();
            var ordersByStatus = await _orderService.GetOrdersByStatusAsync();
            var dailySales = await _orderService.GetDailySalesAsync(DateTime.Now.AddDays(-30), DateTime.Now);

            ViewBag.TotalSales = totalSales;
            ViewBag.OrdersCount = ordersCount;
            ViewBag.AverageOrderValue = ordersCount > 0 ? totalSales / ordersCount : 0;
            ViewBag.OrdersByStatus = ordersByStatus;
            ViewBag.DailySales = dailySales;

            return View();
        }

        private async Task LoadDropdownLists(CreateOrderViewModel viewModel)
        {
            // Load Customers
            var customers = await _customerService.GetAllAsync();
            viewModel.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == viewModel.CustomerId
            }).ToList();
            viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

            // Load Products with price
            var products = await _productService.GetAllAsync();
            viewModel.Products = products.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} - {p.Price:C}",
                // Store price in a data attribute
                // We'll handle this in the view
            }).ToList();
            viewModel.Products.Insert(0, new SelectListItem { Value = "", Text = "-- Select Product --" });

            // Load Cashiers
            var cashiers = await _employeeService.GetActiveEmployeesAsync();
            viewModel.Cashiers = cashiers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == viewModel.CashierId
            }).ToList();
            viewModel.Cashiers.Insert(0, new SelectListItem { Value = "", Text = "-- Select Cashier --" });
        }

    }
}