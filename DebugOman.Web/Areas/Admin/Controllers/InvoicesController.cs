using DebugOman.Application.Interfaces;
using DebugOman.Application.Pdf;
using DebugOman.Application.ViewModels.Invoices;
using DebugOman.Domain.Entities;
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
    public class InvoicesController(
        IInvoiceService invoiceService,
        IOrderService orderService,
        ICustomerService customerService,
        IEmployeeService employeeService,
        IProductCoreService productService,
        IPaymentService paymentService,
        IPaymentMethodService paymentMethodService,
        ILogger<InvoicesController> logger) : Controller
    {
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
                var invoices = await invoiceService.GetFilteredInvoicesAsync(filter);
                var totalRevenue = await invoiceService.GetTotalRevenueAsync(filter.FromDate, filter.ToDate);
                var outstandingAmount = await invoiceService.GetOutstandingAmountAsync();

                ViewBag.Filter = filter;
                ViewBag.TotalRevenue = totalRevenue;
                ViewBag.OutstandingAmount = outstandingAmount;
                ViewBag.InvoicesCount = invoices.Count();
                ViewBag.StatusList = Enum.GetValues(typeof(InvoiceStatus));
                ViewBag.GetStatusColor = new Func<InvoiceStatus, string>(GetStatusColor);
                ViewBag.GetPaymentStatusColor = new Func<PaymentStatus, string>(GetPaymentStatusColor);
                return View(invoices);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading invoices index");
                TempData["Error"] = "An error occurred while loading invoices list.";
                return View(new List<Invoice>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var invoice = await invoiceService.GetInvoiceByIdAsync(id);

                if (invoice == null)
                {
                    TempData["Error"] = $"Invoice with ID {id} not found.";
                    return NotFound();
                }

                var payments = await paymentService.GetPaymentsByInvoiceAsync(id);
                var paymentMethods = await paymentMethodService.GetAllPaymentMethodsAsync();

                ViewBag.Payments = payments;
                ViewBag.PaymentMethods = new SelectList(paymentMethods, "Id", "Name");
                ViewBag.RemainingAmount = invoice.TotalAmount - payments.Sum(p => p.Amount);
                ViewBag.GetStatusColor = new Func<InvoiceStatus, string>(GetStatusColor);
                ViewBag.GetPaymentStatusColor = new Func<PaymentStatus, string>(GetPaymentStatusColor);

                return View(invoice);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error viewing invoice details for ID {InvoiceId}", id);
               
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

                    var createdInvoice = await invoiceService.CreateInvoiceAsync(model);


                    TempData["Success"] = $"Invoice {createdInvoice.InvoiceNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = createdInvoice.Id });
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error creating invoice");
                 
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
                var invoice = await invoiceService.CreateInvoiceFromOrderAsync(orderId);

              
                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} created successfully from order!";
                return RedirectToAction(nameof(Details), new { id = invoice.Id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating invoice from order {OrderId}", orderId);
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
                var oldInvoice = await invoiceService.GetInvoiceByIdAsync(invoiceId);

                var payment = await invoiceService.AddPaymentAsync(invoiceId, paymentMethodId, amount, referenceNumber, GetCurrentUserName());
                TempData["Success"] = $"Payment of {amount:F3} OMR added successfully!";
                return RedirectToAction(nameof(Details), new { id = invoiceId });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error adding payment to invoice {InvoiceId}", invoiceId);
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
                var oldInvoice = await invoiceService.GetInvoiceByIdAsync(id);
                if (oldInvoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return RedirectToAction(nameof(Index));
                }

                var invoice = await invoiceService.UpdateInvoiceStatusAsync(id, status);

                TempData["Success"] = $"Invoice status updated to {status}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating invoice status for {InvoiceId}", id);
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
                var oldInvoice = await invoiceService.GetInvoiceByIdAsync(id);
                if (oldInvoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return RedirectToAction(nameof(Index));
                }

                var result = await invoiceService.CancelInvoiceAsync(id, reason);
                if (result)
                    TempData["Success"] = "Invoice cancelled successfully!";

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error cancelling invoice {InvoiceId}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var invoice = await invoiceService.GetInvoiceByIdAsync(id);

                if (invoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return NotFound();
                }

                return View(invoice);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading delete confirmation for invoice {InvoiceId}", id);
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
                var invoice = await invoiceService.GetInvoiceByIdAsync(id);
                if (invoice == null)
                {
                    TempData["Error"] = $"Invoice with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }
                var result = await invoiceService.DeleteInvoiceAsync(id);

                if (result)
                    TempData["Success"] = $"Invoice {invoice?.InvoiceNumber} deleted successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting invoice {InvoiceId}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }
        public async Task<IActionResult> Download(int id)
        {
            try
            {
                var invoice = await invoiceService.GetInvoiceByIdAsync(id);
                if (invoice == null)
                {
                    TempData["Error"] = "Invoice not found.";
                    return NotFound();
                }

                var payments = await paymentService.GetPaymentsByInvoiceAsync(id);
                var remaining = invoice.TotalAmount - payments.Sum(p => p.Amount);

                var pdfBytes = InvoicePdfDocument.Generate(invoice, payments, remaining);
                var fileName = $"Invoice-{invoice.InvoiceNumber}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error downloading invoice {InvoiceId}", id);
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
                    TotalRevenue = await invoiceService.GetTotalRevenueAsync(),
                    OutstandingAmount = await invoiceService.GetOutstandingAmountAsync(),
                    StatusStats = await invoiceService.GetInvoiceStatusStatisticsAsync(),
                    PaymentMethodStats = await invoiceService.GetPaymentMethodSummaryAsync(),
                    DailyRevenue = await invoiceService.GetDailyRevenueAsync(30)
                };

                statistics.TotalInvoices = statistics.StatusStats.Values.Sum();
                statistics.PaidInvoices = statistics.StatusStats.GetValueOrDefault("Paid", 0);
                statistics.OverdueInvoices = statistics.StatusStats.GetValueOrDefault("Overdue", 0);

                return View(statistics);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading statistics");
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

                var data = await invoiceService.ExportInvoicesToExcelAsync(fromDate, toDate);
                TempData["Success"] = "Invoices exported successfully!";
                return File(data, "text/csv", $"Invoices_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting invoices");
                TempData["Error"] = "Failed to export invoices.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoiceSummary(int id)
        {
            var invoice = await invoiceService.GetInvoiceByIdAsync(id);
            if (invoice == null)
                return Json(new { exists = false });

            var payments = await paymentService.GetPaymentsByInvoiceAsync(id);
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
            var product = await productService.GetByIdAsync(productId);
            if (product == null)
                return Json(new { success = false });

            return Json(new { success = true, price = product.Price, name = product.Name });
        }

        private async Task LoadDropdowns()
        {
            var customers = await customerService.GetCustomersSelectList();
            ViewBag.Customers = new SelectList(customers, "Id", "FullName");

            var cashiers = await employeeService.GetActiveEmployeesAsync();
            ViewBag.Cashiers = new SelectList(cashiers, "Id", "FullName");

            var products = await productService.GetAllAsync();
            ViewBag.Products = new SelectList(products, "Id", "Name");

            var productPrices = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
            ViewBag.ProductPrices = productPrices;

            var orders = await orderService.GetAllOrdersAsync();
            ViewBag.Orders = new SelectList(orders, "Id", "OrderNumber");
        }
    }
}