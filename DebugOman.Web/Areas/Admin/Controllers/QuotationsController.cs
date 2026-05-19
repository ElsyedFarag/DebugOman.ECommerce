using System.Security.Claims;
using DebugOman.Application.DTOs.Quotations;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Web.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class QuotationsController : Controller
    {
        private readonly IQuotationService _quotationService;
        private readonly IUnitOfWork _unitOfWork;

        public QuotationsController(IQuotationService quotationService, IUnitOfWork unitOfWork)
        {
            _quotationService = quotationService;
            _unitOfWork = unitOfWork;
        }

        // GET: Admin/Quotations
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, QuotationStatus? status)
        {
            var query = _unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Include(q => q.CreatedByEmployee)
                .Where(q => !q.IsArchived);

            if (fromDate.HasValue)
                query = query.Where(q => q.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(q => q.CreatedAt <= toDate.Value);

            if (status.HasValue)
                query = query.Where(q => q.Status == status.Value);

            var quotations = await query.OrderByDescending(q => q.CreatedAt).ToListAsync();

            // Calculate statistics
            var totalAmount = quotations.Sum(q => q.TotalAmount);
            var quotationsCount = quotations.Count;
            var convertedCount = quotations.Count(q => q.Status == QuotationStatus.Converted);
            var conversionRate = quotationsCount > 0 ? (double)convertedCount / quotationsCount * 100 : 0;

            // Status colors for badges
            var statusColors = new Dictionary<QuotationStatus, string>
            {
                { QuotationStatus.Draft, "secondary" },
                { QuotationStatus.Sent, "primary" },
                { QuotationStatus.Viewed, "info" },
                { QuotationStatus.Negotiating, "warning" },
                { QuotationStatus.Approved, "success" },
                { QuotationStatus.Accepted, "success" },
                { QuotationStatus.Rejected, "danger" },
                { QuotationStatus.Expired, "dark" },
                { QuotationStatus.Converted, "success" },
                { QuotationStatus.Cancelled, "danger" }
            };

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.TotalAmount = totalAmount;
            ViewBag.QuotationsCount = quotationsCount;
            ViewBag.ConversionRate = conversionRate;
            ViewBag.StatusColors = statusColors;

            return View(quotations);
        }

        // GET: Admin/Quotations/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var quotation = await _quotationService.GetQuotationByIdAsync(id);
            if (quotation == null)
                return NotFound();

            var statusColors = new Dictionary<QuotationStatus, string>
            {
                { QuotationStatus.Draft, "secondary" },
                { QuotationStatus.Sent, "primary" },
                { QuotationStatus.Viewed, "info" },
                { QuotationStatus.Negotiating, "warning" },
                { QuotationStatus.Approved, "success" },
                { QuotationStatus.Accepted, "success" },
                { QuotationStatus.Rejected, "danger" },
                { QuotationStatus.Expired, "dark" },
                { QuotationStatus.Converted, "success" },
                { QuotationStatus.Cancelled, "danger" }
            };

            ViewBag.StatusColors = statusColors;
            return View(quotation);
        }

        // GET: Admin/Quotations/Create
        public async Task<IActionResult> Create()
        {
            var products = await _unitOfWork.Repository<Product>().Query()
                .Where(p => p.IsActive && !p.IsDeleted)
                .Select(p => new { p.Id, p.Name, p.Sku, p.Price })
                .ToListAsync();

            ViewBag.Products = products;
            return View(new CreateQuotationDto
            {
                ValidUntil = DateTime.UtcNow.AddDays(30),
                Items = new List<CreateQuotationItemDto>()
            });
        }

        // POST: Admin/Quotations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateQuotationDto dto)
        {
            if (!ModelState.IsValid)
            {
                var products = await _unitOfWork.Repository<Product>().Query()
                    .Where(p => p.IsActive && !p.IsDeleted)
                    .Select(p => new { p.Id, p.Name, p.Sku, p.Price })
                    .ToListAsync();
                ViewBag.Products = products;
                return View(dto);
            }

            try
            {
                var employeeId = GetCurrentEmployeeId();
                var quotation = await _quotationService.CreateQuotationAsync(dto, employeeId);
                TempData["Success"] = $"Quotation {quotation.QuotationNumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = quotation.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                var products = await _unitOfWork.Repository<Product>().Query()
                    .Where(p => p.IsActive && !p.IsDeleted)
                    .Select(p => new { p.Id, p.Name, p.Sku, p.Price })
                    .ToListAsync();
                ViewBag.Products = products;
                return View(dto);
            }
        }

        // GET: Admin/Quotations/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var quotation = await _quotationService.GetQuotationByIdAsync(id);
            if (quotation == null)
                return NotFound();

            if (quotation.Status != QuotationStatus.Draft)
            {
                TempData["Error"] = "Only draft quotations can be edited";
                return RedirectToAction(nameof(Details), new { id });
            }

            var products = await _unitOfWork.Repository<Product>().Query()
                .Where(p => p.IsActive && !p.IsDeleted)
                .Select(p => new { p.Id, p.Name, p.Sku, p.Price })
                .ToListAsync();

            ViewBag.Products = products;
            ViewBag.Quotation = quotation;

            return View(quotation);
        }

        //// POST: Admin/Quotations/Edit/5
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(int id, [FromBody] UpdateQuotationDto dto)
        //{
        //    if (id != dto.Id)
        //        return BadRequest();

        //    try
        //    {
        //        var employeeId = GetCurrentEmployeeId();
        //        var quotation = await _quotationService.UpdateQuotationAsync(id, dto, employeeId);
        //        return Json(new { success = true, message = "Quotation updated successfully", quotation });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = ex.Message });
        //    }
        //}

        // POST: Admin/Quotations/SendQuotation/5
        [HttpPost]
        public async Task<IActionResult> SendQuotation(int id)
        {
            try
            {
                var employeeId = GetCurrentEmployeeId();
                var quotation = await _quotationService.SendQuotationAsync(id, employeeId);
                TempData["Success"] = $"Quotation {quotation.QuotationNumber} sent successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // POST: Admin/Quotations/UpdateStatus
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, QuotationStatus status, string? reason = null)
        {
            try
            {
                var employeeId = GetCurrentEmployeeId();
                var dto = new UpdateQuotationStatusDto
                {
                    Status = status,
                    RejectionReason = reason,
                    Notes = $"Status updated to {status} by employee",
                    ChangeReason = $"Status changed to {status}"
                };

                var quotation = await _quotationService.UpdateQuotationStatusAsync(id, dto, employeeId);
                TempData["Success"] = $"Quotation status updated to {GetStatusText(status)}";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // POST: Admin/Quotations/AddFollowUp
        [HttpPost]
        public async Task<IActionResult> AddFollowUp(int id, string notes)
        {
            try
            {
                var employeeId = GetCurrentEmployeeId();
                var quotation = await _quotationService.AddFollowUpAsync(id, notes, employeeId);
                TempData["Success"] = "Follow-up added successfully";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // POST: Admin/Quotations/ConvertToOrder/5
        [HttpPost]
        public async Task<IActionResult> ConvertToOrder(int id)
        {
            try
            {
                var employeeId = GetCurrentEmployeeId();
                var order = await _quotationService.ConvertToOrderAsync(id, employeeId);
                TempData["Success"] = $"Quotation converted to Order #{order.OrderNumber} successfully!";
                return Json(new { success = true, id = order.Id, orderNumber = order.OrderNumber });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/Quotations/ConvertToInvoice/5
        [HttpPost]
        public async Task<IActionResult> ConvertToInvoice(int id)
        {
            try
            {
                var employeeId = GetCurrentEmployeeId();
                var invoice = await _quotationService.ConvertToInvoiceAsync(id, employeeId);
                TempData["Success"] = $"Quotation converted to Invoice #{invoice.InvoiceNumber} successfully!";
                return Json(new { success = true, id = invoice.Id, invoiceNumber = invoice.InvoiceNumber });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/Quotations/Delete/5
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _quotationService.DeleteQuotationAsync(id);
                if (result)
                {
                    TempData["Success"] = "Quotation deleted successfully";
                    return RedirectToAction(nameof(Index));
                }
                TempData["Error"] = "Could not delete quotation";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // POST: Admin/Quotations/Archive/5
        [HttpPost]
        public async Task<IActionResult> Archive(int id)
        {
            try
            {
                var result = await _quotationService.ArchiveQuotationAsync(id);
                if (result)
                {
                    TempData["Success"] = "Quotation archived successfully";
                    return RedirectToAction(nameof(Index));
                }
                TempData["Error"] = "Could not archive quotation";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: Admin/Quotations/Print/5
        public async Task<IActionResult> Print(int id)
        {
            var quotation = await _quotationService.GetQuotationByIdAsync(id);
            if (quotation == null)
                return NotFound();

            return View(quotation);
        }

        // GET: Admin/Quotations/GetCustomers
        [HttpGet]
        public async Task<IActionResult> GetCustomers(string search = null)
        {
            var query = _unitOfWork.Repository<Customer>().Query();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.FirstName.Contains(search) ||
                                         c.LastName.Contains(search) ||
                                         c.Email.Contains(search) ||
                                         c.PhoneNumber.Contains(search));
            }

            var customers = await query
                .Select(c => new { c.Id, Name = c.FirstName + " " + c.LastName, c.Email, c.PhoneNumber })
                .Take(20)
                .ToListAsync();

            return Json(customers);
        }

        // GET: Admin/Quotations/GetProducts
        [HttpGet]
        public async Task<IActionResult> GetProducts(string search = null)
        {
            var query = _unitOfWork.Repository<Product>().Query()
                .Where(p => p.IsActive && !p.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));
            }

            var products = await query
                .Select(p => new { p.Id, p.Name, p.Sku, p.Price, p.CompareAtPrice })
                .Take(20)
                .ToListAsync();

            return Json(products);
        }

        // GET: Admin/Quotations/GetProductById/5
        [HttpGet]
        public async Task<IActionResult> GetProductById(int id)
        {
            var product = await _unitOfWork.Repository<Product>().Query()
                .Where(p => p.Id == id && p.IsActive && !p.IsDeleted)
                .Select(p => new { p.Id, p.Name, p.Sku, p.Price, p.CompareAtPrice, HasActiveDiscount = p.HasActiveDiscount(), DiscountedPrice = p.GetDiscountedPrice() })
                .FirstOrDefaultAsync();

            if (product == null)
                return NotFound();

            return Json(product);
        }

        // POST: Admin/Quotations/Export
        [HttpPost]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate, QuotationStatus? status)
        {
            var query = _unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Where(q => !q.IsArchived);

            if (fromDate.HasValue)
                query = query.Where(q => q.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(q => q.CreatedAt <= toDate.Value);

            if (status.HasValue)
                query = query.Where(q => q.Status == status.Value);

            var quotations = await query.OrderByDescending(q => q.CreatedAt).ToListAsync();

            // Build CSV
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Quotation #,Date,Valid Until,Status,Customer,Total Amount,Items Count,Created At");

            foreach (var q in quotations)
            {
                csv.AppendLine($"\"{q.QuotationNumber}\",{q.QuotationDate:yyyy-MM-dd},{q.ValidUntil:yyyy-MM-dd},{GetStatusText(q.Status)},\"{(q.Customer != null ? q.Customer.FirstName + " " + q.Customer.LastName : "Walk-in")}\",{q.TotalAmount:F2},{q.QuotationItems.Count},{q.CreatedAt:yyyy-MM-dd HH:mm}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"Quotations_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
        }

        // GET: Admin/Quotations/GetStatistics
        [HttpGet]
        public async Task<IActionResult> GetStatistics(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var stats = await _quotationService.GetQuotationStatisticsAsync(fromDate, toDate);
            return Json(stats);
        }

        // GET: Admin/Quotations/GetExpiringQuotations
        [HttpGet]
        public async Task<IActionResult> GetExpiringQuotations(int days = 7)
        {
            var quotations = await _quotationService.GetExpiringQuotationsAsync(days);
            return PartialView("_ExpiringQuotationsPartial", quotations);
        }

        private int GetCurrentEmployeeId()
        {
            var userId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                throw new InvalidOperationException("User is not authenticated");

            var employee = _unitOfWork.Repository<Employee>()
                .Query()
                .FirstOrDefault(e => e.IdentityUserId == userId);

            if (employee == null)
                throw new InvalidOperationException("Employee not found for this user");

            return employee.Id;
        }

        private string GetStatusText(QuotationStatus status)
        {
            return status switch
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
        }
    }
}