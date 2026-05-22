using DebugOman.Application.Interfaces;
using DebugOman.Domain.Enums;
using DebugOman.Application.ViewModels.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize] 
    public class OrdersController(
        IOrderService orderService,
        IProductCoreService productService,
        ICustomerService customerService,
        IEmployeeService employeeService,
        ILogger<OrdersController> logger) : Controller
    {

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
                var orders = await orderService.GetAllOrdersAsync(fromDate, toDate, status);

                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
                ViewBag.SelectedStatus = status;
                ViewBag.TotalSales = await orderService.GetTotalSalesAsync(fromDate, toDate);
                ViewBag.OrdersCount = orders.Count();
                ViewBag.StatusList = Enum.GetValues(typeof(OrderStatus));
                ViewBag.StatusColors = GetStatusColors();


                return View(orders);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading orders index");
                TempData["Error"] = "An error occurred while loading orders list.";
                return View(new List<OrderDetailsViewModel>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var order = await orderService.GetOrderByIdAsync(id);

                if (order == null || order.Id == 0)
                {
                    TempData["Error"] = $"Order with ID {id} not found.";
                    return NotFound();
                }

                return View(order);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error viewing order details for ID {OrderId}", id);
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
                logger.LogError(ex, "Error loading create order form");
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
                    var newOrder = await orderService.CreateOrderAsync(viewModel);

                    TempData["Success"] = $"Order {newOrder.OrderNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = newOrder.Id });
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error creating order");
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
                var order = await orderService.GetOrderByIdAsync(id);

                if (order == null || order.Id == 0)
                {
                    TempData["Error"] = $"Order with ID {id} not found.";
                    return NotFound();
                }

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
                logger.LogError(ex, "Error loading edit form for order {OrderId}", id);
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
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var oldOrder = await orderService.GetOrderByIdAsync(id);

                    var updatedOrder = await orderService.UpdateOrderAsync(viewModel);

                    TempData["Success"] = $"Order {updatedOrder.OrderNumber} updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error updating order {OrderId}", id);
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
        public async Task<IActionResult> ChangeStatus(int id, OrderStatus status, bool sendNotification)
        {
            try
            {
                // Log the received value for debugging
                logger.LogInformation($"ChangeStatus called - OrderId: {id}, Status: {status}, SendNotification: {sendNotification}");

                var oldOrder = await orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Pass the sendNotification flag to the service
                await orderService.UpdateOrderStatusAsync(id, status, sendNotification);

                // Set success message based on notification status
                if (sendNotification)
                {
                    TempData["Success"] = $"Order status updated to {status} and notification sent to customer.";
                }
                else
                {
                    TempData["Success"] = $"Order status updated to {status} (notification not sent).";
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error changing order status for {OrderId}", id);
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
                var oldOrder = await orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await orderService.SubmitOrderAsync(id);

                TempData["Success"] = "Order submitted successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error submitting order {OrderId}", id);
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
                var oldOrder = await orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await orderService.ConfirmOrderAsync(id);
                TempData["Success"] = "Order confirmed successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error confirming order {OrderId}", id);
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
                var oldOrder = await orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                var result = await orderService.CancelOrderAsync(id, reason);


                if (result)
                {
                    TempData["Success"] = "Order cancelled successfully!";
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error cancelling order {OrderId}", id);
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
                var oldOrder = await orderService.GetOrderByIdAsync(id);
                if (oldOrder == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                await orderService.UpdatePaymentStatusAsync(id, paymentStatus, paymentMethod);

                
                TempData["Success"] = $"Payment status updated to {paymentStatus}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating payment status for order {OrderId}", id);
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
                var order = await orderService.GetOrderByIdAsync(id);
                if (order == null || order.Id == 0)
                {
                    TempData["Error"] = "Order not found.";
                    return NotFound();
                }

                return View(order);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading delete confirmation for order {OrderId}", id);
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
                var order = await orderService.GetOrderByIdAsync(id);
                if (order == null)
                {
                    TempData["Error"] = $"Order with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                var result = await orderService.DeleteOrderAsync(id);

                if (result)
                {
                    TempData["Success"] = $"Order {order?.OrderNumber} deleted successfully!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting order {OrderId}", id);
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
                var order = await orderService.GetOrderByIdAsync(id);
                if (order == null)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction(nameof(Index));
                }

                var invoice = await orderService.GenerateInvoiceFromOrderAsync(id);
                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} generated successfully!";
                return RedirectToAction("Details", "Invoices", new { area = "Admin", id = invoice.Id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error generating invoice for order {OrderId}", id);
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

                var excelData = await orderService.ExportOrdersToExcelAsync(fromDate, toDate);
                TempData["Success"] = "Orders exported successfully!";
                return File(excelData, "text/csv", $"Orders_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting orders");
                TempData["Error"] = "Failed to export orders.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Statistics()
        {
            try
            {
                var totalSales = await orderService.GetTotalSalesAsync();
                var ordersCount = await orderService.GetOrdersCountAsync();
                var ordersByStatus = await orderService.GetOrdersByStatusAsync();
                var dailySales = await orderService.GetDailySalesAsync(30);

                ViewBag.TotalSales = totalSales;
                ViewBag.OrdersCount = ordersCount;
                ViewBag.AverageOrderValue = ordersCount > 0 ? totalSales / ordersCount : 0;
                ViewBag.OrdersByStatus = ordersByStatus;
                ViewBag.DailySales = dailySales;
                return View();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading order statistics");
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
                var order = await orderService.GetOrderByIdAsync(id);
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
                logger.LogError(ex, "Error getting status history for order {OrderId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            try
            {
                var product = await productService.GetByIdAsync(productId);
                if (product == null)
                    return Json(new { success = false });

                return Json(new { success = true, price = product.Price, name = product.Name });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting product price for {ProductId}", productId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region Private Helpers

        private async Task LoadCreateDropdowns(CreateOrderViewModel viewModel)
        {
            try
            {
                var customers = await customerService.GetCustomersSelectList();
                viewModel.Customers = customers.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.FullName,
                    Selected = c.Id == viewModel.CustomerId
                }).ToList();
                viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

                var products = await productService.GetAllAsync();

                viewModel.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} - {p.Price:F2} OMR",
                    Selected = false
                }).ToList();

                var productPricesDict = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
                ViewBag.ProductPrices = productPricesDict;

                var cashiers = await employeeService.GetActiveEmployeesAsync();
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
                logger.LogError(ex, "Error loading create dropdowns");
                throw;
            }
        }

        private async Task LoadEditDropdowns(EditOrderViewModel viewModel)
        {
            try
            {
                var customers = await customerService.GetCustomersSelectList();
                viewModel.Customers = customers.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.FullName,
                    Selected = c.Id == viewModel.CustomerId
                }).ToList();
                viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Walk-in Customer --" });

                var products = await productService.GetAllAsync();

                var productIdsInOrder = viewModel.OrderItems.Select(x => x.ProductId).ToHashSet();

                viewModel.Products = products.Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} - {p.Price:F3} OMR",
                    Selected = productIdsInOrder.Contains(p.Id.Value)
                }).ToList();

                var productPricesDict = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
                ViewBag.ProductPrices = productPricesDict;
                viewModel.ProductPrices = productPricesDict;

                var cashiers = await employeeService.GetActiveEmployeesAsync();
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
                logger.LogError(ex, "Error loading edit dropdowns");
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