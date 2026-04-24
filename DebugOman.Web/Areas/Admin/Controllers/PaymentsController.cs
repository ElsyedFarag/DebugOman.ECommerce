// DebugOman.Web/Areas/Admin/Controllers/PaymentsController.cs
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PaymentsController : Controller
    {
        private readonly IPaymentService _paymentService;
        private readonly IInvoiceService _invoiceService;
        private readonly ICustomerService _customerService;
        private readonly IAuditLogService _auditLogService;

        public PaymentsController(
            IPaymentService paymentService,
            IInvoiceService invoiceService,
            ICustomerService customerService,
            IAuditLogService auditLogService)
        {
            _paymentService = paymentService;
            _invoiceService = invoiceService;
            _customerService = customerService;
            _auditLogService = auditLogService;
        }

        private async Task<(string userId, string userName)> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
            var userName = User.Identity?.Name ?? "System";
            return (userId, userName);
        }

        private string GetPaymentStatusColor(PaymentTransactionStatus status)
        {
            return status switch
            {
                PaymentTransactionStatus.Pending => "warning",
                PaymentTransactionStatus.Success => "success",
                PaymentTransactionStatus.Failed => "danger",
                PaymentTransactionStatus.Refunded => "info",
                PaymentTransactionStatus.Cancelled => "secondary",
                _ => "secondary"
            };
        }

        // ========================
        // Payment Views
        // ========================

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, PaymentTransactionStatus? status)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var payments = await _paymentService.GetAllPaymentsAsync(fromDate, toDate);

            if (status.HasValue)
            {
                payments = payments.Where(p => p.Status == status.Value);
            }

            var totalAmount = await _paymentService.GetTotalPaymentsAsync(fromDate, toDate);
            var paymentsByMethod = await _paymentService.GetPaymentsByMethodAsync(fromDate, toDate);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.TotalAmount = totalAmount;
            ViewBag.PaymentsCount = payments.Count();
            ViewBag.PaymentsByMethod = paymentsByMethod;
            ViewBag.StatusList = Enum.GetValues(typeof(PaymentTransactionStatus));
            ViewBag.GetStatusColor = new Func<PaymentTransactionStatus, string>(GetPaymentStatusColor);

            await _auditLogService.LogViewAsync(userId, userName, "Payments", null);

            return View(payments);
        }

        public async Task<IActionResult> Details(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _paymentService.GetPaymentByIdAsync(id);
                var paymentMethods = await _paymentService.GetAllPaymentMethodsAsync();

                ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name");
                ViewBag.GetStatusColor = new Func<PaymentTransactionStatus, string>(GetPaymentStatusColor);

                await _auditLogService.LogViewAsync(userId, userName, "Payment", id.ToString());

                return View(payment);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // ========================
        // Create Payment
        // ========================

        [HttpGet]
        public async Task<IActionResult> Create(int? invoiceId)
        {
            var invoices = await _invoiceService.GetAllInvoicesAsync();
            var paymentMethods = await _paymentService.GetAllPaymentMethodsAsync();

            ViewBag.Invoices = new SelectList(invoices.Where(i => i.RemainingAmount > 0), "Id", "InvoiceNumber", invoiceId);
            ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name");
            ViewBag.InvoiceId = invoiceId;

            return View(new Payment
            {
                PaymentDate = DateTime.Now,
                Status = PaymentTransactionStatus.Pending
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber, string? transactionId)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                // Validate amount
                var remainingAmount = await _paymentService.GetRemainingAmountAsync(invoiceId);
                if (amount > remainingAmount)
                {
                    TempData["Error"] = $"Payment amount ({amount:F3} OMR) exceeds remaining amount ({remainingAmount:F3} OMR)";
                    return RedirectToAction(nameof(Create), new { invoiceId });
                }

                var payment = await _paymentService.ProcessPaymentAsync(invoiceId, paymentMethodId, amount, referenceNumber, transactionId, userName);

                await _auditLogService.LogAsync(userId, userName, "Create", "Payment", payment.Id.ToString(),
                    $"Payment of {amount:F3} OMR created for invoice {payment.Invoice?.InvoiceNumber}",
                    null, null, "Payments", "Create", true, null);

                TempData["Success"] = $"Payment of {amount:F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = payment.Id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Create", "Payment", null,
                    "Failed to create payment", null, null, "Payments", "Create", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Create), new { invoiceId });
            }
        }

        // ========================
        // Quick Payment Actions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCashPayment(int invoiceId, decimal amount)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _paymentService.ProcessCashPaymentAsync(invoiceId, amount, userName);

                await _auditLogService.LogAsync(userId, userName, "QuickPayment", "Invoice", invoiceId.ToString(),
                    $"Quick cash payment of {amount:F3} OMR processed", null, null, "Payments", "QuickCashPayment", true, null);

                TempData["Success"] = $"Cash payment of {amount:F3} OMR processed successfully!";
                return RedirectToAction("Details", "Invoices", new { id = invoiceId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Details", "Invoices", new { id = invoiceId });
            }
        }

        // ========================
        // Refund Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> Refund(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _paymentService.GetPaymentByIdAsync(id);

                if (payment.Status == PaymentTransactionStatus.Refunded)
                {
                    TempData["Error"] = "This payment has already been refunded";
                    return RedirectToAction(nameof(Details), new { id });
                }

                ViewBag.MaxRefundAmount = Math.Abs(payment.Amount);
                ViewBag.Payment = payment;

                return View(payment);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Refund(int id, decimal amount, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var refundPayment = await _paymentService.RefundPaymentAsync(id, amount, reason, userName);

                await _auditLogService.LogAsync(userId, userName, "Refund", "Payment", id.ToString(),
                    $"Refund of {amount:F3} OMR processed. Reason: {reason}",
                    null, null, "Payments", "Refund", true, null);

                TempData["Success"] = $"Refund of {amount:F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = refundPayment.Id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Refund", "Payment", id.ToString(),
                    "Failed to process refund", null, null, "Payments", "Refund", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Refund), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefundFull(int id, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _paymentService.GetPaymentByIdAsync(id);
                var refundPayment = await _paymentService.RefundFullPaymentAsync(id, reason, userName);

                await _auditLogService.LogAsync(userId, userName, "RefundFull", "Payment", id.ToString(),
                    $"Full refund of {Math.Abs(payment.Amount):F3} OMR processed. Reason: {reason}",
                    null, null, "Payments", "RefundFull", true, null);

                TempData["Success"] = $"Full refund of {Math.Abs(payment.Amount):F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = refundPayment.Id });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "RefundFull", "Payment", id.ToString(),
                    "Failed to process full refund", null, null, "Payments", "RefundFull", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Refund), new { id });
            }
        }

        // ========================
        // Payment Methods Management
        // ========================

        public async Task<IActionResult> Methods()
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var methods = await _paymentService.GetAllPaymentMethodsAsync();

            await _auditLogService.LogViewAsync(userId, userName, "PaymentMethods", null);

            return View(methods);
        }

        [HttpGet]
        public async Task<IActionResult> CreateMethod()
        {
            return View(new PaymentMethod
            {
                IsActive = true,
                DisplayOrder = 0
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMethod(PaymentMethod paymentMethod)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (ModelState.IsValid)
            {
                try
                {
                    var newMethod = await _paymentService.CreatePaymentMethodAsync(paymentMethod);

                    await _auditLogService.LogCreateAsync(newMethod, userId, userName, "PaymentMethod", newMethod.Id.ToString());

                    TempData["Success"] = $"Payment method '{newMethod.Name}' created successfully!";
                    return RedirectToAction(nameof(Methods));
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Create", "PaymentMethod", null,
                        "Failed to create payment method", null, null, "Payments", "CreateMethod", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            return View(paymentMethod);
        }

        [HttpGet]
        public async Task<IActionResult> EditMethod(int id)
        {
            var method = await _paymentService.GetPaymentMethodByIdAsync(id);
            if (method == null)
                return NotFound();

            return View(method);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMethod(int id, PaymentMethod paymentMethod)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (id != paymentMethod.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var oldMethod = await _paymentService.GetPaymentMethodByIdAsync(id);
                    var updatedMethod = await _paymentService.UpdatePaymentMethodAsync(paymentMethod);

                    await _auditLogService.LogUpdateAsync(oldMethod, updatedMethod, userId, userName, "PaymentMethod", id.ToString());

                    TempData["Success"] = $"Payment method '{updatedMethod.Name}' updated successfully!";
                    return RedirectToAction(nameof(Methods));
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Update", "PaymentMethod", id.ToString(),
                        "Failed to update payment method", null, null, "Payments", "EditMethod", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            return View(paymentMethod);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMethod(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var method = await _paymentService.GetPaymentMethodByIdAsync(id);
                var result = await _paymentService.DeletePaymentMethodAsync(id);

                if (result)
                {
                    await _auditLogService.LogDeleteAsync(method, userId, userName, "PaymentMethod", id.ToString());
                    TempData["Success"] = $"Payment method '{method?.Name}' deleted successfully!";
                }

                return RedirectToAction(nameof(Methods));
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Delete", "PaymentMethod", id.ToString(),
                    "Failed to delete payment method", null, null, "Payments", "DeleteMethod", false, ex.Message);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Methods));
            }
        }

        // ========================
        // Reports & Export
        // ========================

        public async Task<IActionResult> Statistics()
        {
            var (userId, userName) = await GetCurrentUserAsync();

            var totalPayments = await _paymentService.GetTotalPaymentsAsync();
            var paymentsByMethod = await _paymentService.GetPaymentsByMethodAsync();
            var paymentsByStatus = await _paymentService.GetPaymentsStatusSummaryAsync();

            ViewBag.TotalPayments = totalPayments;
            ViewBag.PaymentsByMethod = paymentsByMethod;
            ViewBag.PaymentsByStatus = paymentsByStatus;

            await _auditLogService.LogViewAsync(userId, userName, "PaymentStatistics", null);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var data = await _paymentService.ExportPaymentsToExcelAsync(fromDate, toDate);
            await _auditLogService.LogExportAsync(userId, userName, "Payments", "CSV");
            return File(data, "text/csv", $"Payments_{DateTime.Now:yyyyMMdd}.csv");
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetInvoiceRemainingAmount(int invoiceId)
        {
            try
            {
                var remainingAmount = await _paymentService.GetRemainingAmountAsync(invoiceId);
                return Json(new { success = true, remainingAmount = remainingAmount });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPaymentMethodsForInvoice(int invoiceId)
        {
            var methods = await _paymentService.GetAllPaymentMethodsAsync();
            return Json(methods.Select(m => new { m.Id, m.Name, m.Description }));
        }

        [HttpGet]
        public async Task<IActionResult> VerifyPayment(int id)
        {
            try
            {
                var isValid = await _paymentService.VerifyPaymentAsync(id);
                return Json(new { success = true, isValid = isValid });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}