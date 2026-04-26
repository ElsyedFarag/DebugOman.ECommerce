using DebugOman.Application.Interfaces;
using DebugOman.Application.Services;
using DebugOman.Application.ViewModels.CreditNotes;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class CreditNoteController : Controller
    {
        private readonly ICreditNoteService _creditNoteService;
        private readonly IDeliveryNoteService _deliveryNoteService;
        private readonly IQuotationService _quotationService;
        private readonly ICustomerService _customerService;
        private readonly ILogger<CreditNoteController> _logger;

        public CreditNoteController(
            ICreditNoteService creditNoteService,
            IDeliveryNoteService deliveryNoteService,
            IQuotationService quotationService,
            ICustomerService customerService,
            ILogger<CreditNoteController> logger)
        {
            _creditNoteService = creditNoteService;
            _deliveryNoteService = deliveryNoteService;
            _quotationService = quotationService;
            _customerService = customerService;
            _logger = logger;
        }

        // GET: Admin/CreditNote/Index
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, CreditNoteStatus? status, CreditNoteType? type)
        {
            try
            {
                var creditNotes = await _creditNoteService.GetAllCreditNotesAsync(fromDate, toDate, status, type);
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;
                ViewBag.SelectedStatus = status;
                ViewBag.SelectedType = type;
                return View(creditNotes ?? new List<CreditNote>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading credit notes");
                TempData["Error"] = "An error occurred while loading credit notes.";
                return View(new List<CreditNote>());
            }
        }

        // GET: Admin/CreditNote/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var creditNote = await _creditNoteService.GetCreditNoteByIdAsync(id);
                if (creditNote == null)
                {
                    TempData["Error"] = "Credit note not found.";
                    return RedirectToAction(nameof(Index));
                }

                var viewModel = MapToViewModel(creditNote);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading credit note details for ID: {Id}", id);
                TempData["Error"] = "An error occurred while loading credit note details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/CreditNote/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                var viewModel = new CreateCreditNoteViewModel
                {
                    CreditNoteDate = DateTime.UtcNow,
                    TaxRate = 15
                };

                await LoadSelectLists();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create credit note form");
                TempData["Error"] = "An error occurred while loading the form.";
                return View(new CreateCreditNoteViewModel());
            }
        }

        // POST: Admin/CreditNote/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateCreditNoteViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await LoadSelectLists(viewModel.CustomerId, viewModel.QuotationId, viewModel.DeliveryNoteId);
                return View(viewModel);
            }

            try
            {
                var creditNote = new CreditNote
                {
                    CreditNoteType = viewModel.CreditNoteType,
                    QuotationId = viewModel.QuotationId,
                    DeliveryNoteId = viewModel.DeliveryNoteId,
                    CustomerId = viewModel.CustomerId,
                    CreditNoteDate = viewModel.CreditNoteDate,
                    TaxRate = viewModel.TaxRate,
                    Reason = viewModel.Reason,
                    CreatedBy = User.Identity?.Name ?? "System"
                };

                var items = viewModel.Items.Select(i => new CreditNoteItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    ReturnReason = i.ReturnReason,
                    QuotationItemId = i.QuotationItemId,
                    DeliveryNoteItemId = i.DeliveryNoteItemId
                }).ToList();

                var created = await _creditNoteService.CreateCreditNoteAsync(creditNote, items);
                TempData["Success"] = $"Credit Note {created.CreditNoteNumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = created.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating credit note");
                ModelState.AddModelError("", $"Failed to create credit note: {ex.Message}");
                await LoadSelectLists(viewModel.CustomerId, viewModel.QuotationId, viewModel.DeliveryNoteId);
                return View(viewModel);
            }
        }

        // GET: Admin/CreditNote/CreateReturnFromDelivery
        public async Task<IActionResult> CreateReturnFromDelivery(int? deliveryNoteId)
        {
            try
            {
                var viewModel = new CreateReturnFromDeliveryViewModel();

                if (deliveryNoteId.HasValue)
                {
                    var deliveryNote = await _deliveryNoteService.GetDeliveryNoteByIdAsync(deliveryNoteId.Value);
                    if (deliveryNote != null)
                    {
                        viewModel.DeliveryNoteId = deliveryNoteId.Value;
                        viewModel.Reason = "Customer return";

                        foreach (var item in deliveryNote.Items)
                        {
                            viewModel.Items.Add(new CreateReturnItemViewModel
                            {
                                ProductId = item.ProductId,
                                ProductName = item.ProductName,
                                Quantity = item.QuantityDelivered,
                                UnitPrice = item.Product?.Price ?? 0,
                                ReturnReason = "Customer return"
                            });
                        }
                    }
                }

                await LoadDeliveryNotesSelectList();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading return from delivery form");
                TempData["Error"] = "An error occurred while loading the form.";
                return View(new CreateReturnFromDeliveryViewModel());
            }
        }

        // POST: Admin/CreditNote/CreateReturnFromDelivery
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReturnFromDelivery(CreateReturnFromDeliveryViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await LoadDeliveryNotesSelectList(viewModel.DeliveryNoteId);
                return View(viewModel);
            }

            try
            {
                if (!await _creditNoteService.CanBeReturnedAsync(viewModel.DeliveryNoteId))
                {
                    ModelState.AddModelError("", "This delivery note cannot be returned. Please check the return policy (within 14 days of delivery).");
                    await LoadDeliveryNotesSelectList(viewModel.DeliveryNoteId);
                    return View(viewModel);
                }

                var items = viewModel.Items.Select(i => new CreditNoteItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    ReturnReason = i.ReturnReason ?? viewModel.Reason
                }).ToList();

                var creditNote = await _creditNoteService.CreateReturnFromDeliveryNoteAsync(
                    viewModel.DeliveryNoteId,
                    viewModel.Reason,
                    items,
                    User.Identity?.Name ?? "System");

                TempData["Success"] = $"Return Credit Note {creditNote.CreditNoteNumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = creditNote.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating return credit note");
                ModelState.AddModelError("", $"Failed to create return credit note: {ex.Message}");
                await LoadDeliveryNotesSelectList(viewModel.DeliveryNoteId);
                return View(viewModel);
            }
        }

        // GET: Admin/CreditNote/CreateDiscount
        public async Task<IActionResult> CreateDiscount(int? quotationId)
        {
            try
            {
                var viewModel = new CreateDiscountCreditNoteViewModel();

                if (quotationId.HasValue)
                {
                    var quotation = await _quotationService.GetQuotationByIdAsync(quotationId.Value);
                    if (quotation != null)
                    {
                        viewModel.QuotationId = quotationId.Value;
                        viewModel.Reason = $"Discount for Quotation {quotation.QuotationNumber}";
                    }
                }

                await LoadQuotationsSelectList(viewModel.QuotationId);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading discount credit note form");
                TempData["Error"] = "An error occurred while loading the form.";
                return View(new CreateDiscountCreditNoteViewModel());
            }
        }

        // POST: Admin/CreditNote/CreateDiscount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDiscount(CreateDiscountCreditNoteViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await LoadQuotationsSelectList(viewModel.QuotationId);
                return View(viewModel);
            }

            try
            {
                var creditNote = await _creditNoteService.CreateDiscountCreditNoteAsync(
                    viewModel.QuotationId,
                    viewModel.DiscountAmount,
                    viewModel.Reason,
                    User.Identity?.Name ?? "System");

                TempData["Success"] = $"Discount Credit Note {creditNote.CreditNoteNumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = creditNote.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating discount credit note");
                ModelState.AddModelError("", $"Failed to create discount credit note: {ex.Message}");
                await LoadQuotationsSelectList(viewModel.QuotationId);
                return View(viewModel);
            }
        }

        // POST: Admin/CreditNote/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(UpdateCreditNoteStatusViewModel viewModel)
        {
            try
            {
                switch (viewModel.Status)
                {
                    case CreditNoteStatus.Approved:
                        await _creditNoteService.ApproveCreditNoteAsync(viewModel.Id, viewModel.ApprovedBy ?? User.Identity?.Name ?? "System");
                        TempData["Success"] = "Credit note approved successfully!";
                        break;
                    case CreditNoteStatus.Applied:
                        await _creditNoteService.ApplyCreditNoteAsync(viewModel.Id);
                        TempData["Success"] = "Credit note applied successfully!";
                        break;
                    case CreditNoteStatus.Rejected:
                        await _creditNoteService.RejectCreditNoteAsync(viewModel.Id, viewModel.Note ?? "No reason provided");
                        TempData["Success"] = "Credit note rejected!";
                        break;
                    default:
                        TempData["Error"] = "Invalid status update operation.";
                        return RedirectToAction(nameof(Details), new { id = viewModel.Id });
                }

                return RedirectToAction(nameof(Details), new { id = viewModel.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating status for credit note {Id}", viewModel.Id);
                TempData["Error"] = $"Failed to update status: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id = viewModel.Id });
            }
        }

        // POST: Admin/CreditNote/SoftDelete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(int id)
        {
            try
            {
                var result = await _creditNoteService.SoftDeleteCreditNoteAsync(id, User.Identity?.Name ?? "System");
                if (result)
                {
                    TempData["Success"] = "Credit note deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Credit note not found.";
                }
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting credit note {Id}", id);
                TempData["Error"] = $"Failed to delete credit note: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: Admin/CreditNote/Print/5
        public async Task<IActionResult> Print(int id)
        {
            try
            {
                var creditNote = await _creditNoteService.GetCreditNoteByIdAsync(id);
                if (creditNote == null)
                {
                    TempData["Error"] = "Credit note not found.";
                    return RedirectToAction(nameof(Index));
                }

                var viewModel = MapToViewModel(creditNote);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error printing credit note {Id}", id);
                TempData["Error"] = "An error occurred while printing.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: Admin/CreditNote/ExportExcel
        public async Task<IActionResult> ExportExcel(DateTime? fromDate, DateTime? toDate, CreditNoteStatus? status, CreditNoteType? type)
        {
            try
            {
                var data = await _creditNoteService.ExportCreditNotesToExcelAsync(fromDate, toDate);
                var fileName = $"CreditNotes_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                return File(data, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting credit notes to Excel");
                TempData["Error"] = "An error occurred while exporting data.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/CreditNote/Statistics
        public async Task<IActionResult> Statistics(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var stats = await _creditNoteService.GetCreditNoteStatisticsAsync(fromDate, toDate);
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;
                return View(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading credit note statistics");
                TempData["Error"] = "An error occurred while loading statistics.";
                return View(new CreditNoteStatistics());
            }
        }

        // GET: Admin/CreditNote/GetQuotationDetails (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetQuotationDetails(int id)
        {
            try
            {
                var quotation = await _quotationService.GetQuotationByIdAsync(id);
                if (quotation == null)
                {
                    return Json(new { success = false, message = "Quotation not found." });
                }

                var items = quotation.Items.Select(item => new
                {
                    productId = item.ProductId ?? 0,
                    productName = item.ProductName,
                    productSku = item.ProductSku,
                    quantity = item.Quantity,
                    unitPrice = item.UnitPrice,
                    totalPrice = item.TotalPrice,
                    notes = item.Notes
                });

                var result = new
                {
                    success = true,
                    data = new
                    {
                        quotationId = quotation.Id,
                        quotationNumber = quotation.QuotationNumber,
                        quotationDate = quotation.QuotationDate,
                        customerId = quotation.CustomerId,
                        customerName = quotation.Customer?.FullName,
                        status = quotation.Status.ToString(),
                        items = items
                    }
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quotation details for ID: {Id}", id);
                return Json(new { success = false, message = "An error occurred while loading quotation data." });
            }
        }

        // GET: Admin/CreditNote/GetDeliveryNoteDetails (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetDeliveryNoteDetails(int id)
        {
            try
            {
                var deliveryNote = await _deliveryNoteService.GetDeliveryNoteByIdAsync(id);
                if (deliveryNote == null)
                {
                    return Json(new { success = false, message = "Delivery note not found." });
                }

                var items = deliveryNote.Items.Select(item => new
                {
                    productId = item.ProductId,
                    productName = item.ProductName,
                    productSku = item.ProductSku,
                    quantityDelivered = item.QuantityDelivered,
                    price = item.Product?.Price ?? 0
                });

                var result = new
                {
                    success = true,
                    data = new
                    {
                        deliveryNoteId = deliveryNote.Id,
                        deliveryNoteNumber = deliveryNote.DeliveryNoteNumber,
                        deliveryDate = deliveryNote.DeliveryDate,
                        customerId = deliveryNote.CustomerId,
                        customerName = deliveryNote.Customer?.FullName,
                        items = items
                    }
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting delivery note details for ID: {Id}", id);
                return Json(new { success = false, message = "An error occurred while loading delivery note data." });
            }
        }

        // Helper Methods
        private CreditNoteViewModel MapToViewModel(CreditNote creditNote)
        {
            return new CreditNoteViewModel
            {
                Id = creditNote.Id,
                CreditNoteNumber = creditNote.CreditNoteNumber,
                CreditNoteType = creditNote.CreditNoteType,
                QuotationId = creditNote.QuotationId,
                QuotationNumber = creditNote.Quotation?.QuotationNumber,
                DeliveryNoteId = creditNote.DeliveryNoteId,
                DeliveryNoteNumber = creditNote.DeliveryNote?.DeliveryNoteNumber,
                CustomerId = creditNote.CustomerId,
                CustomerName = creditNote.Customer?.FullName,
                CreditNoteDate = creditNote.CreditNoteDate,
                TotalCreditAmount = creditNote.TotalCreditAmount,
                TaxAmount = creditNote.TaxAmount,
                TaxRate = creditNote.TaxRate,
                Reason = creditNote.Reason,
                Status = creditNote.Status,
                ApprovedAt = creditNote.ApprovedAt,
                ApprovedBy = creditNote.ApprovedBy,
                CreatedAt = creditNote.CreatedAt,
                Items = creditNote.Items.Select(i => new CreditNoteItemViewModel
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    ReturnReason = i.ReturnReason,
                    QuotationItemId = i.QuotationItemId,
                    DeliveryNoteItemId = i.DeliveryNoteItemId
                }).ToList()
            };
        }

        private async Task LoadSelectLists(int? selectedCustomerId = null, int? selectedQuotationId = null, int? selectedDeliveryNoteId = null)
        {
            try
            {
                var customers = await _customerService.GetCategoriesSelectList();
                ViewBag.Customers = new SelectList(customers, "Id", "FullName", selectedCustomerId);

                var quotations = await _quotationService.GetAllQuotationsCanBeConvertedToOrderAsync();
                ViewBag.Quotations = new SelectList(quotations, "Id", "QuotationNumber", selectedQuotationId);

                var deliveryNotes = await _deliveryNoteService.GetAllDeliveryNotesAsync();
                var deliveredNotes = deliveryNotes.Where(dn => dn.Status == DeliveryNoteStatus.Delivered);
                ViewBag.DeliveryNotes = new SelectList(deliveredNotes, "Id", "DeliveryNoteNumber", selectedDeliveryNoteId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading select lists");
                ViewBag.Customers = new SelectList(new List<Customer>(), "Id", "FullName");
                ViewBag.Quotations = new SelectList(new List<Quotation>(), "Id", "QuotationNumber");
                ViewBag.DeliveryNotes = new SelectList(new List<DeliveryNote>(), "Id", "DeliveryNoteNumber");
            }
        }

        private async Task LoadQuotationsSelectList(int? selectedId = null)
        {
            try
            {
                var quotations = await _quotationService.GetAllQuotationsCanBeConvertedToOrderAsync();
                ViewBag.Quotations = new SelectList(quotations, "Id", "QuotationNumber", selectedId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quotations select list");
                ViewBag.Quotations = new SelectList(new List<Quotation>(), "Id", "QuotationNumber");
            }
        }

        private async Task LoadDeliveryNotesSelectList(int? selectedId = null)
        {
            try
            {
                var deliveryNotes = await _deliveryNoteService.GetAllDeliveryNotesAsync();
                var deliveredNotes = deliveryNotes.Where(dn => dn.Status == DeliveryNoteStatus.Delivered);
                ViewBag.DeliveryNotes = new SelectList(deliveredNotes, "Id", "DeliveryNoteNumber", selectedId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delivery notes select list");
                ViewBag.DeliveryNotes = new SelectList(new List<DeliveryNote>(), "Id", "DeliveryNoteNumber");
            }
        }
    }
}