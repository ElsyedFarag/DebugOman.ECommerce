using System.Security.Claims;
using DebugOman.Application.DTOs.Quotations;
using DebugOman.Application.Interfaces;
using DebugOman.Application.Pdf;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Web.Areas.Admin.Controllers   // ✅ FIX: namespace يطابق مجلد Areas/Admin
{
    [Area("Admin")]
    [Authorize]
    public class QuotationsController(
        IQuotationService quotationService,
        IUnitOfWork unitOfWork,
        ILogger<QuotationsController> logger)
        : Controller
    {
        // ─── ألوان الحالات — تُعاد في أكثر من Action ──────
        private static readonly Dictionary<QuotationStatus, string> StatusColors = new()
        {
            { QuotationStatus.Draft,       "secondary" },
            { QuotationStatus.Sent,        "primary"   },
            { QuotationStatus.Viewed,      "info"      },
            { QuotationStatus.Negotiating, "warning"   },
            { QuotationStatus.Approved,    "success"   },
            { QuotationStatus.Accepted,    "success"   },
            { QuotationStatus.Rejected,    "danger"    },
            { QuotationStatus.Expired,     "dark"      },
            { QuotationStatus.Converted,   "success"   },
            { QuotationStatus.Cancelled,   "danger"    }
        };

        // ═══════════════════════════════════════════════════
        //  Index
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Index(
            DateTime? fromDate, DateTime? toDate, QuotationStatus? status)
        {
            var query = unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Include(q => q.CreatedByEmployee)
                .Where(q => !q.IsArchived);

            if (fromDate.HasValue) query = query.Where(q => q.CreatedAt >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(q => q.CreatedAt <= toDate.Value);
            if (status.HasValue) query = query.Where(q => q.Status == status.Value);

            var quotations = await query.OrderByDescending(q => q.CreatedAt).ToListAsync();

            // ✅ FIX: Count > 0 بدل Any()
            var total = quotations.Count;
            var convertedCount = quotations.Count(q => q.Status == QuotationStatus.Converted);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.TotalAmount = quotations.Sum(q => q.TotalAmount);
            ViewBag.QuotationsCount = total;
            ViewBag.ConversionRate = total > 0 ? (double)convertedCount / total * 100 : 0;
            ViewBag.StatusColors = StatusColors;

            return View(quotations);
        }

        // ═══════════════════════════════════════════════════
        //  Details
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Details(int id)
        {
            var quotation = await quotationService.GetQuotationByIdAsync(id);
            if (quotation is null) return NotFound();

            ViewBag.StatusColors = StatusColors;
            return View(quotation);
        }

        // ═══════════════════════════════════════════════════
        //  Create
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await GetProductsSelectListAsync();
            return View(new CreateQuotationDto
            {
                ValidUntil = DateTime.UtcNow.AddDays(30),
                Items = []
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateQuotationDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Products = await GetProductsSelectListAsync();
                return View(dto);
            }

            try
            {
                var quotation = await quotationService.CreateQuotationAsync(dto, GetCurrentEmployeeId());
                TempData["Success"] = $"Quotation {quotation.QuotationNumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = quotation.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.Products = await GetProductsSelectListAsync();
                return View(dto);
            }
        }

        // ═══════════════════════════════════════════════════
        //  Edit
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Edit(int id)
        {
            var quotation = await quotationService.GetQuotationByIdAsync(id);
            if (quotation is null) return NotFound();

            if (quotation.Status != QuotationStatus.Draft)
            {
                TempData["Error"] = "Only draft quotations can be edited.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewBag.Products = await GetProductsSelectListAsync();
            ViewBag.Quotation = quotation;
            return View(quotation);
        }

        // ═══════════════════════════════════════════════════
        //  Send
        // ═══════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> SendQuotation(int id)
        {
            try
            {
                var quotation = await quotationService.SendQuotationAsync(id, GetCurrentEmployeeId());
                TempData["Success"] = $"Quotation {quotation.QuotationNumber} sent successfully!";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending quotation {Id}", id);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ═══════════════════════════════════════════════════
        //  Update Status
        // ═══════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(
            int id, QuotationStatus status, string? reason = null)
        {
            try
            {
                var dto = new UpdateQuotationStatusDto
                {
                    Status = status,
                    RejectionReason = reason,
                    Notes = $"Status updated to {status} by employee",
                    ChangeReason = $"Status changed to {status}"
                };

                await quotationService.UpdateQuotationStatusAsync(id, dto, GetCurrentEmployeeId());
                TempData["Success"] = $"Status updated to {GetStatusText(status)}.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating status for quotation {Id}", id);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ═══════════════════════════════════════════════════
        //  Follow-up
        // ═══════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> AddFollowUp(int id, string notes)
        {
            try
            {
                await quotationService.AddFollowUpAsync(id, notes, GetCurrentEmployeeId());
                TempData["Success"] = "Follow-up added successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ═══════════════════════════════════════════════════
        //  Convert
        // ═══════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> ConvertToOrder(int id)
        {
            try
            {
                var order = await quotationService.ConvertToOrderAsync(id, GetCurrentEmployeeId());
                TempData["Success"] = $"Converted to Order #{order.OrderNumber} successfully!";
                return Json(new { success = true, id = order.Id, orderNumber = order.OrderNumber });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error converting quotation {Id} to order", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ConvertToInvoice(int id)
        {
            try
            {
                var invoice = await quotationService.ConvertToInvoiceAsync(id, GetCurrentEmployeeId());
                TempData["Success"] = $"Converted to Invoice #{invoice.InvoiceNumber} successfully!";
                return Json(new { success = true, id = invoice.Id, invoiceNumber = invoice.InvoiceNumber });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error converting quotation {Id} to invoice", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════
        //  Delete / Archive
        // ═══════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (await quotationService.DeleteQuotationAsync(id))
                {
                    TempData["Success"] = "Quotation deleted successfully.";
                    return RedirectToAction(nameof(Index));
                }
                TempData["Error"] = "Could not delete quotation.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Archive(int id)
        {
            try
            {
                if (await quotationService.ArchiveQuotationAsync(id))
                {
                    TempData["Success"] = "Quotation archived successfully.";
                    return RedirectToAction(nameof(Index));
                }
                TempData["Error"] = "Could not archive quotation.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ═══════════════════════════════════════════════════
        //  Download PDF
        // ═══════════════════════════════════════════════════
        public async Task<IActionResult> Download(int id)
        {
            try
            {
                var quotation = await quotationService.GetQuotationByIdAsync(id);
                if (quotation is null) return NotFound();

                var pdfBytes = QuotationPdfDocument.Generate(quotation);
                return File(pdfBytes, "application/pdf",
                    $"Quotation-{quotation.QuotationNumber}.pdf");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error downloading quotation {Id}", id);
                TempData["Error"] = "An error occurred while generating the PDF.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ═══════════════════════════════════════════════════
        //  API Endpoints (AJAX)
        // ═══════════════════════════════════════════════════
        [HttpGet]
        public async Task<IActionResult> GetCustomers(string? search = null)
        {
            var query = unitOfWork.Repository<Customer>().Query();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c =>
                    c.FirstName.Contains(search) ||
                    c.LastName.Contains(search) ||
                    c.Email.Contains(search) ||
                    c.PhoneNumber.Contains(search));

            var customers = await query
                .Select(c => new
                {
                    c.Id,
                    Name = c.FirstName + " " + c.LastName,
                    c.Email,
                    c.PhoneNumber
                })
                .Take(20)
                .ToListAsync();

            return Json(customers);
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts(string? search = null)
        {
            var query = unitOfWork.Repository<Product>().Query()
                .Where(p => p.IsActive && !p.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p =>
                    p.Name.Contains(search) || p.Sku.Contains(search));

            var products = await query
                .Select(p => new { p.Id, p.Name, p.Sku, p.Price, p.CompareAtPrice })
                .Take(20)
                .ToListAsync();

            return Json(products);
        }

        [HttpGet]
        public async Task<IActionResult> GetProductById(int id)
        {
            var product = await unitOfWork.Repository<Product>().Query()
                .Where(p => p.Id == id && p.IsActive && !p.IsDeleted)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Sku,
                    p.Price,
                    p.CompareAtPrice,
                    HasActiveDiscount = p.HasActiveDiscount(),
                    DiscountedPrice = p.GetDiscountedPrice()
                })
                .FirstOrDefaultAsync();

            return product is null ? NotFound() : Json(product);
        }

        [HttpGet]
        public async Task<IActionResult> GetStatistics(
            DateTime? fromDate = null, DateTime? toDate = null)
        {
            var stats = await quotationService.GetQuotationStatisticsAsync(fromDate, toDate);
            return Json(stats);
        }

        [HttpGet]
        public async Task<IActionResult> GetExpiringQuotations(int days = 7)
        {
            var quotations = await quotationService.GetExpiringQuotationsAsync(days);
            return PartialView("_ExpiringQuotationsPartial", quotations);
        }

        // ═══════════════════════════════════════════════════
        //  Export CSV
        // ═══════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> Export(
            DateTime? fromDate, DateTime? toDate, QuotationStatus? status)
        {
            var query = unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Where(q => !q.IsArchived);

            if (fromDate.HasValue) query = query.Where(q => q.CreatedAt >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(q => q.CreatedAt <= toDate.Value);
            if (status.HasValue) query = query.Where(q => q.Status == status.Value);

            var quotations = await query.OrderByDescending(q => q.CreatedAt).ToListAsync();

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Quotation #,Date,Valid Until,Status,Customer,Total Amount,Items Count,Created At");

            foreach (var q in quotations)
            {
                var customerName = q.Customer is not null
                    ? $"{q.Customer.FirstName} {q.Customer.LastName}"
                    : "Walk-in";

                csv.AppendLine(
                    $"\"{q.QuotationNumber}\"," +
                    $"{q.QuotationDate:yyyy-MM-dd}," +
                    $"{q.ValidUntil:yyyy-MM-dd}," +
                    $"{GetStatusText(q.Status)}," +
                    $"\"{customerName}\"," +
                    $"{q.TotalAmount:F2}," +
                    $"{q.QuotationItems.Count}," +
                    $"{q.CreatedAt:yyyy-MM-dd HH:mm}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv",
                $"Quotations_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
        }

        // ═══════════════════════════════════════════════════
        //  Private Helpers
        // ═══════════════════════════════════════════════════
        private int GetCurrentEmployeeId()
        {
            // ✅ FIX: استخدام ClaimTypes مباشرة بدل string literal
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("User is not authenticated.");

            return unitOfWork.Repository<Employee>().Query()
                .Where(e => e.IdentityUserId == userId)
                .Select(e => e.Id)
                .FirstOrDefault()
                is int eid and > 0
                    ? eid
                    : throw new InvalidOperationException("Employee not found for this user.");
        }

        // ✅ FIX: static — لا تصل لـ instance data
        private static string GetStatusText(QuotationStatus status) => status switch
        {
            QuotationStatus.Draft => "Draft",
            QuotationStatus.Sent => "Sent",
            QuotationStatus.Viewed => "Viewed",
            QuotationStatus.Negotiating => "Negotiating",
            QuotationStatus.Approved => "Approved",
            QuotationStatus.Accepted => "Accepted",
            QuotationStatus.Rejected => "Rejected",
            QuotationStatus.Expired => "Expired",
            QuotationStatus.Converted => "Converted",
            QuotationStatus.Cancelled => "Cancelled",
            _ => "Unknown"
        };

        private async Task<object> GetProductsSelectListAsync()
            => await unitOfWork.Repository<Product>().Query()
                .Where(p => p.IsActive && !p.IsDeleted)
                .Select(p => new { p.Id, p.Name, p.Sku, p.Price })
                .ToListAsync();
    }
}