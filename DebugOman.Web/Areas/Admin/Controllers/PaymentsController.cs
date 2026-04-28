using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Payments;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize] 
    public class PaymentsController : Controller
    {
        private readonly IPaymentService _paymentService;
        private readonly IPaymentMethodService _paymentMethodService;
        private readonly IInvoiceService _invoiceService;
        private readonly ICustomerService _customerService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(
            IPaymentService paymentService,
            IInvoiceService invoiceService,
            ICustomerService customerService,
            IPaymentMethodService paymentMethodService,
            IAuditLogService auditLogService, 
            ILogger<PaymentsController> logger)
        {
            _paymentService = paymentService;
            _invoiceService = invoiceService;
            _customerService = customerService;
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

        [HttpGet]
        public async Task<IActionResult> Index(PaymentFilterViewModel filter)
        {
            try
            {
                var model = await _paymentService.GetFilteredPaymentsAsync(filter);

                var paymentMethods = await _paymentMethodService.GetAllPaymentMethodsAsync();
                ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name", filter.PaymentMethodId);
                ViewBag.StatusList = Enum.GetValues(typeof(PaymentStatus));

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    null
                );

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payments index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Payment", null,
                    $"Failed to load payments list: {ex.Message}", null, null,
                    "Payments", "Index", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading payments list.";
                return View(new PaymentListViewModel());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var model = await _paymentService.GetPaymentDetailsAsync(id);

                if (model == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Payment", id.ToString(),
                        $"Payment with ID {id} not found", null, null,
                        "Payments", "Details", false, "Payment not found"
                    );
                    TempData["Error"] = $"Payment with ID {id} not found.";
                    return NotFound();
                }

                // تسجيل عملية عرض تفاصيل الدفعة
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    id.ToString()
                );

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing payment details for ID {PaymentId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Payment", id.ToString(),
                    $"Failed to load payment details: {ex.Message}", null, null,
                    "Payments", "Details", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? invoiceId)
        {
            try
            {
                var model = await _paymentService.GetCreatePaymentViewModelAsync(invoiceId);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create payment form");
                TempData["Error"] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreatePaymentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var invoices = await _invoiceService.GetAllInvoicesAsync();
                var paymentMethods = await _paymentMethodService.GetAllPaymentMethodsAsync();
                model.Invoices = new SelectList(invoices.Where(i => i.RemainingAmount > 0), "Id", "InvoiceNumber", model.InvoiceId).ToList();
                model.PaymentMethods = new SelectList(paymentMethods, "Id", "Name", model.PaymentMethodId).ToList();
                return View(model);
            }

            try
            {
                // جلب الفاتورة قبل الدفع لتسجيل الحالة القديمة
                var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(model.InvoiceId);

                var payment = await _paymentService.ProcessPaymentAsync(model, GetCurrentUserName());

                // جلب الفاتورة بعد الدفع لتسجيل الحالة الجديدة
                var newInvoice = await _invoiceService.GetInvoiceByIdAsync(model.InvoiceId);

                // تسجيل تحديث الفاتورة
                await _auditLogService.LogUpdateAsync(
                    oldInvoice,
                    newInvoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    model.InvoiceId.ToString()
                );

                // تسجيل عملية إنشاء الدفعة
                await _auditLogService.LogCreateAsync(
                    payment,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    payment.Id.ToString()
                );

                TempData["Success"] = $"Payment of {model.Amount:F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = payment.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating payment for invoice {InvoiceId}", model.InvoiceId);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Create", "Payment", null,
                    $"Failed to create payment: {ex.Message}",
                    JsonSerializer.Serialize(model), null,
                    "Payments", "Create", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Create), new { invoiceId = model.InvoiceId });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCashPayment(int invoiceId, decimal amount)
        {
            try
            {
                // جلب الفاتورة قبل الدفع
                var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(invoiceId);
                if (oldInvoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return RedirectToAction("Details", "Invoices", new { id = invoiceId });
                }

                var payment = await _paymentService.ProcessCashPaymentAsync(invoiceId, amount, GetCurrentUserName());

                // جلب الفاتورة بعد الدفع
                var newInvoice = await _invoiceService.GetInvoiceByIdAsync(invoiceId);

                // تسجيل تحديث الفاتورة
                await _auditLogService.LogUpdateAsync(
                    oldInvoice,
                    newInvoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    invoiceId.ToString()
                );

                // تسجيل عملية الدفعة السريعة
                await _auditLogService.LogCreateAsync(
                    payment,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    payment.Id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "QuickPayment", "Invoice", invoiceId.ToString(),
                    $"Quick cash payment of {amount} OMR processed", null, null,
                    "Payments", "QuickCashPayment", true, null
                );

                TempData["Success"] = $"Cash payment of {amount:F3} OMR processed successfully!";
                return RedirectToAction("Details", "Invoices", new { id = invoiceId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing quick cash payment for invoice {InvoiceId}", invoiceId);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "QuickPayment", "Invoice", invoiceId.ToString(),
                    $"Failed to process quick cash payment: {ex.Message}",
                    JsonSerializer.Serialize(new { invoiceId, amount }), null,
                    "Payments", "QuickCashPayment", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction("Details", "Invoices", new { id = invoiceId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Refund(int id)
        {
            try
            {
                var model = await _paymentService.GetProcessRefundViewModelAsync(id);

                if (model == null)
                {
                    TempData["Error"] = "Payment not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (model.MaxRefundableAmount <= 0.001m)
                {
                    TempData["Error"] = "This payment has already been fully refunded";
                    return RedirectToAction(nameof(Details), new { id });
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading refund form for payment {PaymentId}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Refund(ProcessRefundViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var oldPayment = await _paymentService.GetPaymentDetailsAsync(model.PaymentId);
                var oldInvoice = await _invoiceService.GetInvoiceByIdAsync(oldPayment?.InvoiceId ?? 0);

                var refundPayment = await _paymentService.ProcessRefundAsync(model, GetCurrentUserName());

                var newInvoice = await _invoiceService.GetInvoiceByIdAsync(oldPayment?.InvoiceId ?? 0);
                var newPayment = await _paymentService.GetPaymentDetailsAsync(model.PaymentId);

                await _auditLogService.LogUpdateAsync(
                    oldInvoice,
                    newInvoice,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Invoice",
                    oldPayment?.InvoiceId.ToString()
                );

                await _auditLogService.LogUpdateAsync(
                    oldPayment,
                    newPayment,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    model.PaymentId.ToString()
                );

                await _auditLogService.LogCreateAsync(
                    refundPayment,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    refundPayment.Id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Refund", "Payment", model.PaymentId.ToString(),
                    $"Refund of {model.Amount} OMR processed. Reason: {model.Reason ?? "N/A"}",
                    JsonSerializer.Serialize(model), null,
                    "Payments", "Refund", true, null
                );

                TempData["Success"] = $"Refund of {model.Amount:F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = refundPayment.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing refund for payment {PaymentId}", model.PaymentId);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Refund", "Payment", model.PaymentId.ToString(),
                    $"Failed to process refund: {ex.Message}",
                    JsonSerializer.Serialize(model), null,
                    "Payments", "Refund", false, ex.Message
                );
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Refund), new { id = model.PaymentId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Statistics(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var model = await _paymentService.GetStatisticsAsync(fromDate, toDate);

                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

                // تسجيل عملية عرض الإحصائيات
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "PaymentStatistics",
                    null
                );

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment statistics");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "PaymentStatistics", null,
                    $"Failed to load statistics: {ex.Message}", null, null,
                    "Payments", "Statistics", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading statistics.";
                return View(new PaymentStatisticsViewModel());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(PaymentFilterViewModel filter)
        {
            try
            {
                // تسجيل عملية التصدير
                await _auditLogService.LogExportAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Payment",
                    "CSV"
                );

                var data = await _paymentService.ExportPaymentsToExcelAsync(filter);

                var fileName = $"Payments_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                TempData["Success"] = "Payments exported successfully!";
                return File(data, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting payments");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Export", "Payment", null,
                    $"Failed to export payments: {ex.Message}",
                    JsonSerializer.Serialize(filter), null,
                    "Payments", "Export", false, ex.Message
                );
                TempData["Error"] = "Failed to export payments.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoiceRemainingAmount(int invoiceId)
        {
            try
            {
                var remainingAmount = await _paymentService.GetInvoiceRemainingAmountAsync(invoiceId);
                return Json(new { success = true, remainingAmount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting remaining amount for invoice {InvoiceId}", invoiceId);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> VerifyPayment(int id)
        {
            try
            {
                var isValid = await _paymentService.VerifyPaymentAsync(id);

                // تسجيل عملية التحقق (اختياري - قد لا تريد تسجيل كل عملية تحقق لتجنب كمية البيانات)
                if (isValid)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Verify", "Payment", id.ToString(),
                        "Payment verified successfully", null, null,
                        "Payments", "VerifyPayment", true, null
                    );
                }

                return Json(new { success = true, isValid });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment {PaymentId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Verify", "Payment", id.ToString(),
                    $"Failed to verify payment: {ex.Message}", null, null,
                    "Payments", "VerifyPayment", false, ex.Message
                );
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}