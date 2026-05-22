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
    public class PaymentsController(
        IPaymentService paymentService,
        IInvoiceService invoiceService,
        ICustomerService customerService,
        IPaymentMethodService paymentMethodService,
        ILogger<PaymentsController> logger) : Controller
    {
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
                var model = await paymentService.GetFilteredPaymentsAsync(filter);

                var paymentMethods = await paymentMethodService.GetAllPaymentMethodsAsync();
                ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name", filter.PaymentMethodId);
                ViewBag.StatusList = Enum.GetValues(typeof(PaymentStatus));


                return View(model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading payments index");
                TempData["Error"] = "An error occurred while loading payments list.";
                return View(new PaymentListViewModel());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var model = await paymentService.GetPaymentDetailsAsync(id);

                if (model == null)
                {
                    TempData["Error"] = $"Payment with ID {id} not found.";
                    return NotFound();
                }


                return View(model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error viewing payment details for ID {PaymentId}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? invoiceId)
        {
            try
            {
                var model = await paymentService.GetCreatePaymentViewModelAsync(invoiceId);
                return View(model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading create payment form");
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
                var invoices = await invoiceService.GetAllInvoicesAsync();
                var paymentMethods = await paymentMethodService.GetAllPaymentMethodsAsync();
                model.Invoices = new SelectList(invoices.Where(i => i.RemainingAmount > 0), "Id", "InvoiceNumber", model.InvoiceId).ToList();
                model.PaymentMethods = new SelectList(paymentMethods, "Id", "Name", model.PaymentMethodId).ToList();
                return View(model);
            }

            try
            {
                var oldInvoice = await invoiceService.GetInvoiceByIdAsync(model.InvoiceId);

                var payment = await paymentService.ProcessPaymentAsync(model, GetCurrentUserName());

                TempData["Success"] = $"Payment of {model.Amount:F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = payment.Id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating payment for invoice {InvoiceId}", model.InvoiceId);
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
                var oldInvoice = await invoiceService.GetInvoiceByIdAsync(invoiceId);
                if (oldInvoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return RedirectToAction("Details", "Invoices", new { id = invoiceId });
                }

                var payment = await paymentService.ProcessCashPaymentAsync(invoiceId, amount, GetCurrentUserName());
                TempData["Success"] = $"Cash payment of {amount:F3} OMR processed successfully!";
                return RedirectToAction("Details", "Invoices", new { id = invoiceId });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing quick cash payment for invoice {InvoiceId}", invoiceId);
                TempData["Error"] = ex.Message;
                return RedirectToAction("Details", "Invoices", new { id = invoiceId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Refund(int id)
        {
            try
            {
                var model = await paymentService.GetProcessRefundViewModelAsync(id);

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
                logger.LogError(ex, "Error loading refund form for payment {PaymentId}", id);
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
                var oldPayment = await paymentService.GetPaymentDetailsAsync(model.PaymentId);
                var oldInvoice = await invoiceService.GetInvoiceByIdAsync(oldPayment?.InvoiceId ?? 0);

                var refundPayment = await paymentService.ProcessRefundAsync(model, GetCurrentUserName());

                var newInvoice = await invoiceService.GetInvoiceByIdAsync(oldPayment?.InvoiceId ?? 0);
                var newPayment = await paymentService.GetPaymentDetailsAsync(model.PaymentId);

                TempData["Success"] = $"Refund of {model.Amount:F3} OMR processed successfully!";
                return RedirectToAction(nameof(Details), new { id = refundPayment.Id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing refund for payment {PaymentId}", model.PaymentId);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Refund), new { id = model.PaymentId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Statistics(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var model = await paymentService.GetStatisticsAsync(fromDate, toDate);

                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

                return View(model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading payment statistics");
                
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
               
                var data = await paymentService.ExportPaymentsToExcelAsync(filter);

                var fileName = $"Payments_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                TempData["Success"] = "Payments exported successfully!";
                return File(data, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting payments");
                TempData["Error"] = "Failed to export payments.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoiceRemainingAmount(int invoiceId)
        {
            try
            {
                var remainingAmount = await paymentService.GetInvoiceRemainingAmountAsync(invoiceId);
                return Json(new { success = true, remainingAmount });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting remaining amount for invoice {InvoiceId}", invoiceId);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> VerifyPayment(int id)
        {
            try
            {
                var isValid = await paymentService.VerifyPaymentAsync(id);

                return Json(new { success = true, isValid });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error verifying payment {PaymentId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}