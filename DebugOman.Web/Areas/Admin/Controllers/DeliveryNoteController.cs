using DebugOman.Application.Interfaces;
using DebugOman.Application.Services;
using DebugOman.Application.ViewModels.DeliveryNotes;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DeliveryNoteController : Controller
    {
        private readonly IDeliveryNoteService _deliveryNoteService;
        private readonly IQuotationService _quotationService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly ILogger<DeliveryNoteController> _logger;

        public DeliveryNoteController(
            IDeliveryNoteService deliveryNoteService,
            IQuotationService quotationService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            ILogger<DeliveryNoteController> logger)
        {
            _deliveryNoteService = deliveryNoteService;
            _quotationService = quotationService;
            _customerService = customerService;
            _employeeService = employeeService;
            _logger = logger;
        }

        // GET: Admin/DeliveryNote/Index
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, DeliveryNoteStatus? status)
        {
            try
            {
                var deliveryNotes = await _deliveryNoteService.GetAllDeliveryNotesAsync(fromDate, toDate, status);
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;
                ViewBag.SelectedStatus = status;
                return View(deliveryNotes ?? new List<DeliveryNote>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delivery notes");
                TempData["Error"] = "An error occurred while loading delivery notes.";
                return View(new List<DeliveryNote>());
            }
        }

        // GET: Admin/DeliveryNote/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var deliveryNote = await _deliveryNoteService.GetDeliveryNoteByIdAsync(id);
                if (deliveryNote == null)
                {
                    TempData["Error"] = "Delivery note not found.";
                    return RedirectToAction(nameof(Index));
                }

                var viewModel = MapToViewModel(deliveryNote);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delivery note details for ID: {Id}", id);
                TempData["Error"] = "An error occurred while loading delivery note details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/DeliveryNote/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                var viewModel = new CreateDeliveryNoteViewModel
                {
                    DeliveryDate = DateTime.UtcNow,
                    ExpectedDeliveryDate = DateTime.UtcNow.AddDays(3)
                };
                var quotations = await _quotationService.GetAllQuotationsCanBeConvertedToOrderAsync();
                ViewBag.Quotations = new SelectList(quotations, "Id", "QuotationNumber");
                await LoadSelectLists(viewModel.CustomerId, viewModel.PreparedById);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create delivery note form");
                TempData["Error"] = "An error occurred while loading the form.";
                return View(new CreateDeliveryNoteViewModel());
            }
        }

        // POST: Admin/DeliveryNote/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateDeliveryNoteViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await LoadSelectLists(viewModel.CustomerId, viewModel.PreparedById);
                return View(viewModel);
            }

            try
            {
                var deliveryNote = new DeliveryNote
                {
                    QuotationId = viewModel.QuotationId,
                    CustomerId = viewModel.CustomerId,
                    PreparedById = viewModel.PreparedById,
                    DeliveryDate = viewModel.DeliveryDate,
                    ExpectedDeliveryDate = viewModel.ExpectedDeliveryDate,
                    ShippingAddress = viewModel.ShippingAddress,
                    TrackingNumber = viewModel.TrackingNumber,
                    Carrier = viewModel.Carrier,
                    Notes = viewModel.Notes,
                    CreatedBy = User.Identity?.Name ?? "System"
                };

                var items = viewModel.Items.Select(i => new DeliveryNoteItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    ProductSku = i.ProductSku,
                    QuantityDelivered = i.QuantityDelivered,
                    QuantityRemaining = i.QuantityRemaining,
                    Notes = i.Notes,
                    QuotationItemId = i.QuotationItemId
                }).ToList();

                var created = await _deliveryNoteService.CreateDeliveryNoteAsync(deliveryNote, items);
                TempData["Success"] = $"Delivery Note {created.DeliveryNoteNumber} created successfully!";
                return RedirectToAction(nameof(Details), new { id = created.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating delivery note");
                ModelState.AddModelError("", $"Failed to create delivery note: {ex.Message}");
                await LoadSelectLists(viewModel.CustomerId, viewModel.PreparedById);
                return View(viewModel);
            }
        }

        // GET: Admin/DeliveryNote/CreateFromQuotation/5
        public async Task<IActionResult> CreateFromQuotation(int quotationId)
        {
            try
            {
                var quotation = await _quotationService.GetQuotationByIdAsync(quotationId);
                if (quotation == null)
                {
                    TempData["Error"] = "Quotation not found.";
                    return RedirectToAction("Details", "Quotation", new { id = quotationId, area = "Admin" });
                }

                if (!quotation.CanBeConvertedToOrder())
                {
                    TempData["Error"] = $"Cannot create delivery note from quotation with status: {quotation.Status}";
                    return RedirectToAction("Details", "Quotation", new { id = quotationId, area = "Admin" });
                }

                var viewModel = new CreateDeliveryNoteViewModel
                {
                    QuotationId = quotationId,
                    CustomerId = quotation.CustomerId,
                    DeliveryDate = DateTime.UtcNow,
                    ExpectedDeliveryDate = DateTime.UtcNow.AddDays(3),
                    ShippingAddress = quotation.DeliveryAddress,
                    Notes = $"Created from Quotation: {quotation.QuotationNumber}"
                };

                foreach (var item in quotation.Items)
                {
                    viewModel.Items.Add(new CreateDeliveryNoteItemViewModel
                    {
                        ProductId = item.ProductId ?? 0,
                        ProductName = item.ProductName,
                        ProductSku = item.ProductSku,
                        QuantityDelivered = item.Quantity,
                        QuantityRemaining = 0,
                        QuotationItemId = item.Id,
                        Notes = item.Notes
                    });
                }

                // Store additional data for display
                ViewBag.QuotationNumber = quotation.QuotationNumber;
                ViewBag.CustomerName = quotation.Customer?.FullName ?? "N/A";

                await LoadSelectLists(quotation.CustomerId, null);
                TempData["Info"] = "Creating delivery note from quotation. Please review the items.";
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating delivery note from quotation {QuotationId}", quotationId);
                TempData["Error"] = "An error occurred while creating delivery note from quotation.";
                return RedirectToAction("Details", "Quotation", new { id = quotationId, area = "Admin" });
            }
        }
        // GET: Admin/DeliveryNote/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var deliveryNote = await _deliveryNoteService.GetDeliveryNoteByIdAsync(id);
                if (deliveryNote == null)
                {
                    TempData["Error"] = "Delivery note not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (deliveryNote.Status != DeliveryNoteStatus.Pending && deliveryNote.Status != DeliveryNoteStatus.InTransit)
                {
                    TempData["Warning"] = $"Cannot edit delivery note with status: {deliveryNote.Status}";
                    return RedirectToAction(nameof(Details), new { id });
                }

                var viewModel = new UpdateDeliveryNoteViewModel
                {
                    Id = deliveryNote.Id,
                    ExpectedDeliveryDate = deliveryNote.ExpectedDeliveryDate,
                    ShippingAddress = deliveryNote.ShippingAddress,
                    TrackingNumber = deliveryNote.TrackingNumber,
                    Carrier = deliveryNote.Carrier,
                    Notes = deliveryNote.Notes
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for delivery note {Id}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/DeliveryNote/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdateDeliveryNoteViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(viewModel);
            }

            try
            {
                var deliveryNote = new DeliveryNote
                {
                    Id = viewModel.Id,
                    ExpectedDeliveryDate = viewModel.ExpectedDeliveryDate,
                    ShippingAddress = viewModel.ShippingAddress,
                    TrackingNumber = viewModel.TrackingNumber,
                    Carrier = viewModel.Carrier,
                    Notes = viewModel.Notes,
                    UpdatedBy = User.Identity?.Name ?? "System"
                };

                var updated = await _deliveryNoteService.UpdateDeliveryNoteAsync(deliveryNote);
                TempData["Success"] = "Delivery note updated successfully!";
                return RedirectToAction(nameof(Details), new { id = updated.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating delivery note {Id}", viewModel.Id);
                ModelState.AddModelError("", $"Failed to update delivery note: {ex.Message}");
                return View(viewModel);
            }
        }

        // POST: Admin/DeliveryNote/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(UpdateDeliveryNoteStatusViewModel viewModel)
        {
            try
            {
                var deliveryNote = await _deliveryNoteService.UpdateDeliveryNoteStatusAsync(
                    viewModel.Id,
                    viewModel.Status,
                    viewModel.Note);

                if (viewModel.Status == DeliveryNoteStatus.Delivered && !string.IsNullOrEmpty(viewModel.ReceivedBy))
                {
                    await _deliveryNoteService.ConfirmDeliveryAsync(viewModel.Id, viewModel.ReceivedBy);
                }

                TempData["Success"] = $"Delivery note status updated to {viewModel.Status}!";
                return RedirectToAction(nameof(Details), new { id = viewModel.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating status for delivery note {Id}", viewModel.Id);
                TempData["Error"] = $"Failed to update status: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id = viewModel.Id });
            }
        }

        // POST: Admin/DeliveryNote/ConfirmDelivery
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmDelivery(ConfirmDeliveryViewModel viewModel)
        {
            try
            {
                var deliveryNote = await _deliveryNoteService.ConfirmDeliveryAsync(viewModel.Id, viewModel.ReceivedBy);
                TempData["Success"] = $"Delivery confirmed by {viewModel.ReceivedBy}!";
                return RedirectToAction(nameof(Details), new { id = viewModel.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming delivery for note {Id}", viewModel.Id);
                TempData["Error"] = $"Failed to confirm delivery: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id = viewModel.Id });
            }
        }

        // POST: Admin/DeliveryNote/SoftDelete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(int id)
        {
            try
            {
                var result = await _deliveryNoteService.SoftDeleteDeliveryNoteAsync(id, User.Identity?.Name ?? "System");
                if (result)
                {
                    TempData["Success"] = "Delivery note deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Delivery note not found.";
                }
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting delivery note {Id}", id);
                TempData["Error"] = $"Failed to delete delivery note: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: Admin/DeliveryNote/Print/5
        public async Task<IActionResult> Print(int id)
        {
            try
            {
                var deliveryNote = await _deliveryNoteService.GetDeliveryNoteByIdAsync(id);
                if (deliveryNote == null)
                {
                    TempData["Error"] = "Delivery note not found.";
                    return RedirectToAction(nameof(Index));
                }

                var viewModel = MapToViewModel(deliveryNote);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error printing delivery note {Id}", id);
                TempData["Error"] = "An error occurred while printing.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: Admin/DeliveryNote/ExportExcel
        public async Task<IActionResult> ExportExcel(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var data = await _deliveryNoteService.ExportDeliveryNotesToExcelAsync(fromDate, toDate);
                var fileName = $"DeliveryNotes_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                return File(data, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting delivery notes to Excel");
                TempData["Error"] = "An error occurred while exporting data.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/DeliveryNote/Statistics
        public async Task<IActionResult> Statistics(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var stats = await _deliveryNoteService.GetDeliveryNoteStatisticsAsync(fromDate, toDate);
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;
                return View(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delivery note statistics");
                TempData["Error"] = "An error occurred while loading statistics.";
                return View(new DeliveryNoteStatistics());
            }
        }

        // GET: Admin/DeliveryNote/GetDeliveryNotesJson (for AJAX)
        [HttpGet]
        public async Task<IActionResult> GetDeliveryNotesJson(DateTime? fromDate, DateTime? toDate, DeliveryNoteStatus? status)
        {
            try
            {
                var deliveryNotes = await _deliveryNoteService.GetAllDeliveryNotesAsync(fromDate, toDate, status);
                var result = deliveryNotes.Select(dn => new
                {
                    dn.Id,
                    dn.DeliveryNoteNumber,
                    CustomerName = dn.Customer?.FullName,
                    dn.DeliveryDate,
                    dn.Status,
                    dn.TrackingNumber,
                    dn.ReceivedBy
                });
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting delivery notes JSON");
                return Json(new { error = ex.Message });
            }
        }
        // GET: Admin/DeliveryNote/GetQuotationDetails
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
                        customerAddress = quotation.Customer?.Address,
                        deliveryAddress = quotation.DeliveryAddress,
                        status = quotation.Status.ToString(),
                        items = items,
                        notes = quotation.InternalNotes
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
        // Helper Methods
        private DeliveryNoteViewModel MapToViewModel(DeliveryNote deliveryNote)
        {
            return new DeliveryNoteViewModel
            {
                Id = deliveryNote.Id,
                DeliveryNoteNumber = deliveryNote.DeliveryNoteNumber,
                QuotationId = deliveryNote.QuotationId,
                QuotationNumber = deliveryNote.Quotation?.QuotationNumber,
                CustomerId = deliveryNote.CustomerId,
                CustomerName = deliveryNote.Customer?.FullName,
                PreparedById = deliveryNote.PreparedById,
                PreparedByName = deliveryNote.PreparedBy?.FullName,
                DeliveryDate = deliveryNote.DeliveryDate,
                ExpectedDeliveryDate = deliveryNote.ExpectedDeliveryDate,
                ShippingAddress = deliveryNote.ShippingAddress,
                TrackingNumber = deliveryNote.TrackingNumber,
                Carrier = deliveryNote.Carrier,
                Status = deliveryNote.Status,
                Notes = deliveryNote.Notes,
                IsFullyDelivered = deliveryNote.IsFullyDelivered,
                ReceivedAt = deliveryNote.ReceivedAt,
                ReceivedBy = deliveryNote.ReceivedBy,
                CreatedAt = deliveryNote.CreatedAt,
                Items = deliveryNote.Items.Select(i => new DeliveryNoteItemViewModel
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    ProductSku = i.ProductSku,
                    QuantityDelivered = i.QuantityDelivered,
                    QuantityRemaining = i.QuantityRemaining,
                    Notes = i.Notes,
                    QuotationItemId = i.QuotationItemId
                }).ToList()
            };
        }

        private async Task LoadSelectLists(int? selectedCustomerId = null, int? selectedEmployeeId = null)
        {
            try
            {
                var customers = await _customerService.GetCategoriesSelectList();
                ViewBag.Customers = new SelectList(customers, "Id", "FullName", selectedCustomerId);

                var employees = await _employeeService.GetAllAsync();
                ViewBag.Employees = new SelectList(employees, "Id", "FullName", selectedEmployeeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading select lists");
                ViewBag.Customers = new SelectList(new List<Customer>(), "Id", "FullName");
                ViewBag.Employees = new SelectList(new List<Employee>(), "Id", "FullName");
            }
        }
    }
}