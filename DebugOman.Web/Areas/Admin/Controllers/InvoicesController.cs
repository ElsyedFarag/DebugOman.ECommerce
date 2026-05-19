using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Invoices;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Services.Pdf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize] 
    public class InvoicesController : Controller
    {
        private readonly IInvoiceService _invoiceService;
        private readonly IOrderService _orderService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly IProductCoreService _productService;
        private readonly IPaymentService _paymentService;
        private readonly IPaymentMethodService _paymentMethodService;
        private readonly IAuditLogService _auditLogService; 
        private readonly ILogger<InvoicesController> _logger;
        public InvoicesController(
            IInvoiceService invoiceService,
            IOrderService orderService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IProductCoreService productService,
            IPaymentService paymentService,
            IPaymentMethodService paymentMethodService,
            IAuditLogService auditLogService,
            ILogger<InvoicesController> logger) 
        {
            _invoiceService = invoiceService;
            _orderService = orderService;
            _customerService = customerService;
            _employeeService = employeeService;
            _productService = productService;
            _paymentService = paymentService;
            _paymentMethodService = paymentMethodService;
            _auditLogService = auditLogService;
            _logger = logger;
        }

        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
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

        public async Task<IActionResult> Index(InvoiceFilterViewModel filter)
        {
            try
            {
                var invoices = await _invoiceService.GetFilteredInvoicesAsync(filter);
                var totalRevenue = await _invoiceService.GetTotalRevenueAsync(filter.FromDate, filter.ToDate);
                var outstandingAmount = await _invoiceService.GetOutstandingAmountAsync();

                ViewBag.Filter = filter;
                ViewBag.TotalRevenue = totalRevenue;
                ViewBag.OutstandingAmount = outstandingAmount;
                ViewBag.InvoicesCount = invoices.Count();
                ViewBag.StatusList = Enum.GetValues(typeof(InvoiceStatus));
                ViewBag.GetStatusColor = new Func<InvoiceStatus, string>(GetStatusColor);
                ViewBag.GetPaymentStatusColor = new Func<PaymentStatus, string>(GetPaymentStatusColor);

                // تسجيل عملية عرض قائمة الفواتير
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    null
                );

                return View(invoices);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading invoices index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Invoice", null,
                    $"Failed to load invoices list: {ex.Message}", null, null,
                    "Invoices", "Index", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading invoices list.";
                return View(new List<Invoice>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByIdAsync(id);

                if (invoice == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Invoice", id.ToString(),
                        $"Invoice with ID {id} not found", null, null,
                        "Invoices", "Details", false, "Invoice not found"
                    );
                    TempData["Error"] = $"Invoice with ID {id} not found.";
                    return NotFound();
                }

                var payments = await _paymentService.GetPaymentsByInvoiceAsync(id);
                var paymentMethods = await _paymentMethodService.GetAllPaymentMethodsAsync();

                ViewBag.Payments = payments;
                ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name");
                ViewBag.RemainingAmount = invoice.TotalAmount - payments.Sum(p => p.Amount);
                ViewBag.GetStatusColor = new Func<InvoiceStatus, string>(GetStatusColor);
                ViewBag.GetPaymentStatusColor = new Func<PaymentStatus, string>(GetPaymentStatusColor);

                // تسجيل عملية عرض تفاصيل الفاتورة
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    id.ToString()
                );

                return View(invoice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing invoice details for ID {InvoiceId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Invoice", id.ToString(),
                    $"Failed to load invoice details: {ex.Message}", null, null,
                    "Invoices", "Details", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading invoice details.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View(new CreateInvoiceViewModel
            {
                InvoiceDate = DateTime.Now,
                Status = InvoiceStatus.Issued,
                PaymentStatus = PaymentStatus.Pending,
                Discount = 0,
                Tax = 0,
                ShippingCost = 0,
                InvoiceItems = new List<InvoiceItemViewModel>()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateInvoiceViewModel model)
        {
            ModelState.Remove("SubTotal");
            ModelState.Remove("TotalAmount");

            if (ModelState.IsValid)
            {
                try
                {
                    if (model.InvoiceItems == null || !model.InvoiceItems.Any())
                    {
                        ModelState.AddModelError("", "Please add at least one product to the invoice.");
                        await LoadDropdowns();
                        return View(model);
                    }

                    var createdInvoice = await _invoiceService.CreateInvoiceAsync(model);

                    // تسجيل عملية إنشاء الفاتورة
                    await _auditLogService.LogCreateAsync(
                        createdInvoice,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Invoice",
                        createdInvoice.Id.ToString()
                    );

                    TempData["Success"] = $"Invoice {createdInvoice.InvoiceNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = createdInvoice.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating invoice");
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Create", "Invoice", null,
                        $"Failed to create invoice: {ex.Message}",
                        JsonSerializer.Serialize(model), null,
                        "Invoices", "Create", false, ex.Message
                    );
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadDropdowns();
            return View(model);
        }

        public async Task<IActionResult> CreateFromOrder(int orderId)
        {
            try
            {
                var invoice = await _invoiceService.CreateInvoiceFromOrderAsync(orderId);

                // تسجيل عملية إنشاء فاتورة من طلب
                await _auditLogService.LogCreateAsync(
                    invoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    invoice.Id.ToString()
                );

                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} created successfully from order!";
                return RedirectToAction(nameof(Details), new { id = invoice.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating invoice from order {OrderId}", orderId);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Create", "Invoice", null,
                    $"Failed to create invoice from order {orderId}: {ex.Message}", null, null,
                    "Invoices", "CreateFromOrder", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(int invoiceId, decimal amount, int paymentMethodId, string? referenceNumber = null)
        {
            try
            {
                // جلب الفاتورة قبل الدفع لتسجيل الحالة القديمة
                var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(invoiceId);

                var payment = await _invoiceService.AddPaymentAsync(invoiceId, paymentMethodId, amount, referenceNumber, GetCurrentUserName());

                // جلب الفاتورة بعد الدفع لتسجيل الحالة الجديدة
                var newInvoice = await _invoiceService.GetInvoiceByIdAsync(invoiceId);

                // تسجيل عملية الدفع (تحديث الفاتورة)
                await _auditLogService.LogUpdateAsync(
                    oldInvoice,
                    newInvoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    invoiceId.ToString()
                );

                // تسجيل منفصل لعملية الدفع نفسها
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Payment", "Invoice", invoiceId.ToString(),
                    $"Payment of {amount} OMR added via payment method ID {paymentMethodId}. Reference: {referenceNumber ?? "N/A"}",
                    JsonSerializer.Serialize(new { invoiceId, amount, paymentMethodId, referenceNumber }), null,
                    "Invoices", "AddPayment", true, null
                );

                TempData["Success"] = $"Payment of {amount:F3} OMR added successfully!";
                return RedirectToAction(nameof(Details), new { id = invoiceId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding payment to invoice {InvoiceId}", invoiceId);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Payment", "Invoice", invoiceId.ToString(),
                    $"Failed to add payment: {ex.Message}",
                    JsonSerializer.Serialize(new { invoiceId, amount, paymentMethodId, referenceNumber }), null,
                    "Invoices", "AddPayment", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = invoiceId });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, InvoiceStatus status)
        {
            try
            {
                var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(id);
                if (oldInvoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return RedirectToAction(nameof(Index));
                }

                var invoice = await _invoiceService.UpdateInvoiceStatusAsync(id, status);
                var newInvoice = await _invoiceService.GetInvoiceByIdAsync(id);

                // تسجيل عملية تغيير الحالة
                await _auditLogService.LogUpdateAsync(
                    oldInvoice,
                    newInvoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    id.ToString()
                );

                TempData["Success"] = $"Invoice status updated to {status}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating invoice status for {InvoiceId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Invoice", id.ToString(),
                    $"Failed to update invoice status: {ex.Message}", null, null,
                    "Invoices", "UpdateStatus", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            try
            {
                var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(id);
                if (oldInvoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return RedirectToAction(nameof(Index));
                }

                var result = await _invoiceService.CancelInvoiceAsync(id, reason);
                var newInvoice = await _invoiceService.GetInvoiceByIdAsync(id);

                // تسجيل عملية إلغاء الفاتورة
                await _auditLogService.LogUpdateAsync(
                    oldInvoice,
                    newInvoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    id.ToString()
                );

                // تسجيل سبب الإلغاء بشكل منفصل
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Cancel", "Invoice", id.ToString(),
                    $"Invoice cancelled. Reason: {reason}", null, null,
                    "Invoices", "Cancel", true, null
                );

                if (result)
                    TempData["Success"] = "Invoice cancelled successfully!";

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling invoice {InvoiceId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Cancel", "Invoice", id.ToString(),
                    $"Failed to cancel invoice: {ex.Message}", null, null,
                    "Invoices", "Cancel", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByIdAsync(id);

                if (invoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return NotFound();
                }

                return View(invoice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for invoice {InvoiceId}", id);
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
                var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
                if (invoice == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "Invoice", id.ToString(),
                        $"Attempted to delete non-existent invoice with ID {id}", null, null,
                        "Invoices", "DeleteConfirmed", false, "Invoice not found"
                    );
                    TempData["Error"] = $"Invoice with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // تسجيل عملية حذف الفاتورة (Soft Delete)
                await _auditLogService.LogDeleteAsync(
                    invoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    id.ToString()
                );

                var result = await _invoiceService.DeleteInvoiceAsync(id);

                if (result)
                    TempData["Success"] = $"Invoice {invoice?.InvoiceNumber} deleted successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting invoice {InvoiceId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "Invoice", id.ToString(),
                    $"Failed to delete invoice: {ex.Message}", null, null,
                    "Invoices", "DeleteConfirmed", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        public async Task<IActionResult> Print(int id)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
                if (invoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return NotFound();
                }

                var payments = await _paymentService.GetPaymentsByInvoiceAsync(id);
                ViewBag.Payments = payments;
                ViewBag.RemainingAmount = invoice.TotalAmount - payments.Sum(p => p.Amount);

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(),
                    "Print", "Invoice", id.ToString(),
                    "Invoice printed", null, null,
                    "Invoices", "Print", true, null
                );

                return View(invoice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error printing invoice {InvoiceId}", id);
                TempData["Error"] = "An error occurred while printing.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        public async Task<IActionResult> Download(int id)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
                if (invoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return NotFound();
                }

                var payments = await _paymentService.GetPaymentsByInvoiceAsync(id);
                var remaining = invoice.TotalAmount - payments.Sum(p => p.Amount);

                var pdfBytes = InvoicePdfDocument.Generate(invoice, payments, remaining);

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(),
                    "Download", "Invoice", id.ToString(),
                    "Invoice downloaded as PDF", null, null,
                    "Invoices", "Download", true, null
                );

                var fileName = $"Invoice-{invoice.InvoiceNumber}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading invoice {InvoiceId}", id);
                TempData["Error"] = "An error occurred while generating the PDF.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }


        public async Task<IActionResult> Statistics()
        {
            try
            {
                var statistics = new InvoiceStatisticsViewModel
                {
                    TotalRevenue = await _invoiceService.GetTotalRevenueAsync(),
                    OutstandingAmount = await _invoiceService.GetOutstandingAmountAsync(),
                    StatusStats = await _invoiceService.GetInvoiceStatusStatisticsAsync(),
                    PaymentMethodStats = await _invoiceService.GetPaymentMethodSummaryAsync(),
                    DailyRevenue = await _invoiceService.GetDailyRevenueAsync(30)
                };

                statistics.TotalInvoices = statistics.StatusStats.Values.Sum();
                statistics.PaidInvoices = statistics.StatusStats.GetValueOrDefault("Paid", 0);
                statistics.OverdueInvoices = statistics.StatusStats.GetValueOrDefault("Overdue", 0);

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "InvoiceStatistics",
                    null
                );

                return View(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading statistics");
                TempData["Error"] = "An error occurred while loading statistics.";
                return View(new InvoiceStatisticsViewModel());
            }
        }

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
                    "Invoice",
                    "CSV"
                );

                var data = await _invoiceService.ExportInvoicesToExcelAsync(fromDate, toDate);
                TempData["Success"] = "Invoices exported successfully!";
                return File(data, "text/csv", $"Invoices_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting invoices");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Export", "Invoice", null,
                    $"Failed to export invoices: {ex.Message}", null, null,
                    "Invoices", "Export", false, ex.Message
                );
                TempData["Error"] = "Failed to export invoices.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoiceSummary(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
            if (invoice == null)
                return Json(new { exists = false });

            var payments = await _paymentService.GetPaymentsByInvoiceAsync(id);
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

        private async Task LoadDropdowns()
        {
            var customers = await _customerService.GetCustomersSelectList();
            ViewBag.Customers = new SelectList(customers, "Id", "FullName");

            var cashiers = await _employeeService.GetActiveEmployeesAsync();
            ViewBag.Cashiers = new SelectList(cashiers, "Id", "FullName");

            var products = await _productService.GetAllAsync();
            ViewBag.Products = new SelectList(products, "Id", "Name");

            var productPrices = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
            ViewBag.ProductPrices = productPrices;

            var orders = await _orderService.GetAllOrdersAsync();
            ViewBag.Orders = new SelectList(orders, "Id", "OrderNumber");
        }
    }
}