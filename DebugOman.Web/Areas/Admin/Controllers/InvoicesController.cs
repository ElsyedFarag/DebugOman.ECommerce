using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class InvoicesController : Controller
    {
        private readonly IInvoiceService _invoiceService;
        private readonly IOrderService _orderService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly IAuditLogService _auditLogService;

        public InvoicesController(
            IInvoiceService invoiceService,
            IOrderService orderService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IAuditLogService auditLogService)
        {
            _invoiceService = invoiceService;
            _orderService = orderService;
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

        // GET: Invoices
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, InvoiceStatus? status)
        {
            var invoices = await _invoiceService.GetAllInvoicesAsync(fromDate, toDate, status);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.TotalRevenue = await _invoiceService.GetTotalRevenueAsync(fromDate, toDate);
            ViewBag.TotalInvoices = invoices.Count();

            return View(invoices);
        }

        // GET: Invoices/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
            if (invoice == null)
                return NotFound();

            var payments = invoice.Payments?.ToList() ?? new List<Payment>();
            ViewBag.Payments = payments;
            ViewBag.RemainingAmount = invoice.TotalAmount - payments.Sum(p => p.Amount);

            return View(invoice);
        }

        // GET: Invoices/CreateFromOrder/5
        public async Task<IActionResult> CreateFromOrder(int orderId)
        {
            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order == null || order.Id == 0)
                return NotFound();

            try
            {
                var invoice = await _invoiceService.CreateInvoiceFromOrderAsync(orderId, order.CashierId);
                TempData["Success"] = $"Invoice {invoice.InvoiceNumber} created successfully from order {order.OrderNumber}!";
                return RedirectToAction(nameof(Details), new { id = invoice.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Invoices/AddPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _invoiceService.AddPaymentAsync(invoiceId, paymentMethodId, amount, referenceNumber, userName);
                TempData["Success"] = $"Payment of {amount:C} added successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = invoiceId });
        }

        // POST: Invoices/ProcessPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(int invoiceId, decimal amount, int paymentMethodId, string? referenceNumber)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var payment = await _invoiceService.ProcessPaymentAsync(invoiceId, amount, paymentMethodId, referenceNumber);
                TempData["Success"] = $"Payment of {amount:C} processed successfully! Reference: {payment.ReferenceNumber}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = invoiceId });
        }

        // POST: Invoices/Export
        [HttpPost]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var data = await _invoiceService.ExportInvoicesToExcelAsync(fromDate, toDate);
            return File(data, "text/csv", $"Invoices_{DateTime.Now:yyyyMMdd}.csv");
        }

        // GET: Invoices/Statistics
        public async Task<IActionResult> Statistics()
        {
            var statusStats = await _invoiceService.GetInvoiceStatusStatisticsAsync();
            var revenueStats = await _invoiceService.GetDailyRevenueAsync(30);
            var paymentMethodStats = await _invoiceService.GetPaymentMethodSummaryAsync();
            var totalRevenue = await _invoiceService.GetTotalRevenueAsync();

            ViewBag.StatusStats = statusStats;
            ViewBag.RevenueStats = revenueStats;
            ViewBag.PaymentMethodStats = paymentMethodStats;
            ViewBag.TotalRevenue = totalRevenue;

            return View();
        }
    }
}