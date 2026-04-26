// DebugOman.Web/Areas/Admin/Controllers/InvoicesController.cs
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Threading.Tasks;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class InvoicesController : Controller
    {
        private readonly IInvoiceService _invoiceService;
        private readonly IOrderService _orderService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly IProductCoreService _productService;
        private readonly IAuditLogService _auditLogService;
        private readonly IPaymentService _paymentService;
        public InvoicesController(
            IInvoiceService invoiceService,
            IOrderService orderService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IProductCoreService productService,
            IAuditLogService auditLogService,
            IPaymentService paymentService)
        {
            _invoiceService = invoiceService;
            _orderService = orderService;
            _customerService = customerService;
            _employeeService = employeeService;
            _productService = productService;
            _auditLogService = auditLogService;
            _paymentService = paymentService;
        }

        private async Task<(string userId, string userName)> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
            var userName = User.Identity?.Name ?? "System";
            return (userId, userName);
        }

        // ========================
        // Helper Methods
        // ========================

        private async Task<IEnumerable<PaymentMethod>> GetPaymentMethods()
        {
            return await _paymentService.GetAllPaymentMethodsAsync();

        }

        private string GetStatusColor(InvoiceStatus status)
        {
            return status switch
            {
                InvoiceStatus.Draft => "secondary",
                InvoiceStatus.Issued => "info",
                InvoiceStatus.Paid => "success",
                InvoiceStatus.PartiallyPaid => "warning",
                InvoiceStatus.Overdue => "danger",
                InvoiceStatus.Cancelled => "dark",
                _ => "secondary"
            };
        }

        private string GetPaymentStatusColor(PaymentStatus status)
        {
            return status switch
            {
                PaymentStatus.Pending => "warning",
                PaymentStatus.Partial => "info",
                PaymentStatus.Paid => "success",
                _ => "secondary"
            };
        }

        // ========================
        // Invoice Views
        // ========================

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, InvoiceStatus? status)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var invoices = await _invoiceService.GetAllInvoicesAsync(fromDate, toDate, status);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.TotalRevenue = await _invoiceService.GetTotalRevenueAsync(fromDate, toDate);
            ViewBag.OutstandingAmount = await _invoiceService.GetOutstandingAmountAsync();
            ViewBag.InvoicesCount = invoices.Count();
            ViewBag.StatusList = Enum.GetValues(typeof(InvoiceStatus));
            ViewBag.GetStatusColor = new Func<InvoiceStatus, string>(GetStatusColor);
            ViewBag.GetPaymentStatusColor = new Func<PaymentStatus, string>(GetPaymentStatusColor);

            await _auditLogService.LogViewAsync(userId, userName, "Invoices", null);

            return View(invoices);
        }

        public async Task<IActionResult> Details(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);

            if (invoice == null || invoice.Id == 0)
                return NotFound();

            var payments = await _invoiceService.GetInvoicePaymentsAsync(id);
            var paymentMethods = await GetPaymentMethods();

            ViewBag.Payments = payments;
            ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name");
            ViewBag.RemainingAmount = invoice.TotalAmount - payments.Sum(p => p.Amount);
            ViewBag.GetStatusColor = new Func<InvoiceStatus, string>(GetStatusColor);
            ViewBag.GetPaymentStatusColor = new Func<PaymentStatus, string>(GetPaymentStatusColor);

            await _auditLogService.LogViewAsync(userId, userName, "Invoice", id.ToString());

            return View(invoice);
        }

        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View(new Invoice
            {
                InvoiceDate = DateTime.Now,
                Status = InvoiceStatus.Draft,
                PaymentStatus = PaymentStatus.Pending
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Invoice invoice, List<InvoiceItem> invoiceItems)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            ModelState.Remove(nameof(invoice.InvoiceNumber));
            ModelState.Remove(nameof(invoice.SubTotal));
            ModelState.Remove(nameof(invoice.TotalAmount));

            if (ModelState.IsValid)
            {
                try
                {
                    if (invoiceItems == null || !invoiceItems.Any())
                    {
                        ModelState.AddModelError("", "At least one product is required");
                        await LoadDropdowns();
                        return View(invoice);
                    }

                    var validItems = invoiceItems.Where(i => i.ProductId > 0 && i.Quantity > 0).ToList();
                    if (!validItems.Any())
                    {
                        ModelState.AddModelError("", "Please add at least one valid product");
                        await LoadDropdowns();
                        return View(invoice);
                    }

                    var newInvoice = await _invoiceService.CreateInvoiceDirectlyAsync(invoice, validItems);

                    await _auditLogService.LogCreateAsync(newInvoice, userId, userName, "Invoice", newInvoice.Id.ToString());

                    TempData["Success"] = $"Invoice {newInvoice.InvoiceNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = newInvoice.Id });
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Create", "Invoice", null,
                        "Failed to create invoice", null, null, "Invoices", "Create", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadDropdowns();
            return View(invoice);
        }

        public async Task<IActionResult> CreateFromOrder(int orderId)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var invoice = await _invoiceService.CreateInvoiceFromOrderAsync(orderId);
                await _auditLogService.LogCreateAsync(invoice, userId, userName, "Invoice", invoice.Id.ToString());
                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} created successfully from order!";
                return RedirectToAction(nameof(Details), new { id = invoice.Id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "CreateFromOrder", "Invoice", null,
                    "Failed to create invoice from order", null, null, "Invoices", "CreateFromOrder", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);

            if (invoice == null || invoice.Id == 0)
                return NotFound();

            var customers = await _customerService.GetCategoriesSelectList();
            ViewBag.Customers = new SelectList(customers, "Id", "FullName", invoice.CustomerId);
            ViewBag.StatusList = Enum.GetValues(typeof(InvoiceStatus));

            return View(invoice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Invoice invoice)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (id != invoice.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(id);
                    var updatedInvoice = await _invoiceService.UpdateInvoiceAsync(invoice);

                    await _auditLogService.LogUpdateAsync(oldInvoice, updatedInvoice, userId, userName, "Invoice", id.ToString());

                    TempData["Success"] = $"Invoice {updatedInvoice.InvoiceNumber} updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Update", "Invoice", id.ToString(),
                        "Failed to update invoice", null, null, "Invoices", "Edit", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var customers = await _customerService.GetCategoriesSelectList();
            ViewBag.Customers = new SelectList(customers, "Id", "FullName", invoice.CustomerId);
            ViewBag.StatusList = Enum.GetValues(typeof(InvoiceStatus));

            return View(invoice);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);

            if (invoice == null || invoice.Id == 0)
                return NotFound();

            return View(invoice);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
                var result = await _invoiceService.DeleteInvoiceAsync(id);

                if (result)
                {
                    await _auditLogService.LogDeleteAsync(invoice, userId, userName, "Invoice", id.ToString());
                    TempData["Success"] = $"Invoice {invoice?.InvoiceNumber} deleted successfully!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Delete", "Invoice", id.ToString(),
                    "Failed to delete invoice", null, null, "Invoices", "Delete", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Payment Actions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _invoiceService.AddPaymentAsync(invoiceId, paymentMethodId, amount, referenceNumber, userName);
                await _auditLogService.LogAsync(userId, userName, "AddPayment", "Invoice", invoiceId.ToString(),
                    $"Payment of {amount:F3} OMR added", null, null, "Invoices", "AddPayment", true, null);

                TempData["Success"] = $"Payment of {amount:F3} OMR added successfully!";
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "AddPayment", "Invoice", invoiceId.ToString(),
                    "Failed to add payment", null, null, "Invoices", "AddPayment", false, ex.Message);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = invoiceId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(int invoiceId, decimal amount, int paymentMethodId, string? referenceNumber)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _invoiceService.ProcessPaymentAsync(invoiceId, amount, paymentMethodId, referenceNumber);
                await _auditLogService.LogAsync(userId, userName, "ProcessPayment", "Invoice", invoiceId.ToString(),
                    $"Payment of {amount:F3} OMR processed", null, null, "Invoices", "ProcessPayment", true, null);

                TempData["Success"] = $"Payment of {amount:F3} OMR processed successfully!";
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "ProcessPayment", "Invoice", invoiceId.ToString(),
                    "Failed to process payment", null, null, "Invoices", "ProcessPayment", false, ex.Message);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = invoiceId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefundPayment(int paymentId, decimal amount, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var payments = await _invoiceService.GetInvoicePaymentsAsync(paymentId);
            var payment = payments.FirstOrDefault();

            try
            {
                var result = await _invoiceService.RefundPaymentAsync(paymentId, amount, reason);

                if (result)
                {
                    await _auditLogService.LogAsync(userId, userName, "Refund", "Payment", paymentId.ToString(),
                        $"Refund of {amount:F3} OMR processed. Reason: {reason}", null, null, "Invoices", "RefundPayment", true, null);
                    TempData["Success"] = $"Refund of {amount:F3} OMR processed successfully!";
                }
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Refund", "Payment", paymentId.ToString(),
                    "Failed to process refund", null, null, "Invoices", "RefundPayment", false, ex.Message);
                TempData["Error"] = ex.Message;
            }

            var invoiceId = payment?.InvoiceId ?? 0;
            return RedirectToAction(nameof(Details), new { id = invoiceId });
        }

        // ========================
        // Status Actions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, InvoiceStatus status)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var invoice = await _invoiceService.UpdateInvoiceStatusAsync(id, status);
                await _auditLogService.LogAsync(userId, userName, "UpdateStatus", "Invoice", id.ToString(),
                    $"Invoice status changed to {status}", null, null, "Invoices", "UpdateStatus", true, null);

                TempData["Success"] = $"Invoice status updated to {status}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "UpdateStatus", "Invoice", id.ToString(),
                    "Failed to update status", null, null, "Invoices", "UpdateStatus", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var result = await _invoiceService.CancelInvoiceAsync(id, reason);

                if (result)
                {
                    await _auditLogService.LogAsync(userId, userName, "Cancel", "Invoice", id.ToString(),
                        $"Invoice cancelled. Reason: {reason}", null, null, "Invoices", "Cancel", true, null);
                    TempData["Success"] = "Invoice cancelled successfully!";
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Cancel", "Invoice", id.ToString(),
                    "Failed to cancel invoice", null, null, "Invoices", "Cancel", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Print & Export
        // ========================

        public async Task<IActionResult> Print(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);

            if (invoice == null || invoice.Id == 0)
                return NotFound();

            var payments = await _invoiceService.GetInvoicePaymentsAsync(id);
            ViewBag.Payments = payments;
            ViewBag.RemainingAmount = invoice.TotalAmount - payments.Sum(p => p.Amount);

            return View(invoice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var data = await _invoiceService.ExportInvoicesToExcelAsync(fromDate, toDate);
            await _auditLogService.LogExportAsync(userId, userName, "Invoices", "CSV");
            return File(data, "text/csv", $"Invoices_{DateTime.Now:yyyyMMdd}.csv");
        }

        // ========================
        // Statistics
        // ========================

        public async Task<IActionResult> Statistics()
        {
            var (userId, userName) = await GetCurrentUserAsync();

            var statusStats = await _invoiceService.GetInvoiceStatusStatisticsAsync();
            var revenueStats = await _invoiceService.GetDailyRevenueAsync(30);
            var paymentMethodStats = await _invoiceService.GetPaymentMethodSummaryAsync();
            var totalRevenue = await _invoiceService.GetTotalRevenueAsync();
            var outstandingAmount = await _invoiceService.GetOutstandingAmountAsync();

            ViewBag.StatusStats = statusStats;
            ViewBag.RevenueStats = revenueStats;
            ViewBag.PaymentMethodStats = paymentMethodStats;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.OutstandingAmount = outstandingAmount;

            await _auditLogService.LogViewAsync(userId, userName, "InvoiceStatistics", null);

            return View();
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetInvoiceSummary(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
            if (invoice == null || invoice.Id == 0)
                return Json(new { exists = false });

            var payments = await _invoiceService.GetInvoicePaymentsAsync(id);
            var paidAmount = payments.Sum(p => p.Amount);

            return Json(new
            {
                exists = true,
                invoiceNumber = invoice.InvoiceNumber,
                totalAmount = invoice.TotalAmount,
                paidAmount = paidAmount,
                remainingAmount = invoice.TotalAmount - paidAmount,
                status = invoice.Status.ToString(),
                paymentStatus = invoice.PaymentStatus.ToString()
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

        private async Task LoadDropdowns()
        {
            var customers = await _customerService.GetCategoriesSelectList();
            ViewBag.Customers = new SelectList(customers, "Id", "FullName");

            var cashiers = await _employeeService.GetActiveEmployeesAsync();
            ViewBag.Cashiers = new SelectList(cashiers, "Id", "FullName");

            var products = await _productService.GetAllAsync();
            ViewBag.Products = new SelectList(products, "Id", "Name");

            var productPrices = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
            ViewBag.ProductPrices = productPrices;
        }
    }
}