using System.Text;
using System.Text.Json;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Quotations;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class QuotationsController : Controller
    {
        private readonly IQuotationService _quotationService;
        private readonly IProductCoreService _productService;
        private readonly ICustomerService _customerService;
        private readonly IEmployeeService _employeeService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<QuotationsController> _logger;

        public QuotationsController(
            IQuotationService quotationService,
            IProductCoreService productService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IAuditLogService auditLogService,
            ILogger<QuotationsController> logger)
        {
            _quotationService = quotationService;
            _productService = productService;
            _customerService = customerService;
            _employeeService = employeeService;
            _auditLogService = auditLogService;
            _logger = logger;
        }

        private (string userId, string userName) GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
            var userName = User.Identity?.Name ?? "System";
            return (userId, userName);
        }

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, QuotationStatus? status)
        {
            try
            {
                var (userId, userName) = GetCurrentUser();
                var quotations = await _quotationService.GetAllQuotationsAsync(fromDate, toDate, status);
                var stats = await _quotationService.GetQuotationStatisticsAsync(fromDate, toDate);

                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
                ViewBag.SelectedStatus = status;
                ViewBag.Statistics = stats;

                await _auditLogService.LogViewAsync(userId, userName, "Quotation");
                return View(quotations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quotations index");
                TempData["Error"] = "An error occurred while loading quotations list.";
                return View(new List<QuotationViewModel>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var (userId, userName) = GetCurrentUser();
                var quotation = await _quotationService.GetQuotationByIdAsync(id);

                if (quotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                await _auditLogService.LogViewAsync(userId, userName, "Quotation", id.ToString());

                var viewModel = new QuotationDetailsViewModel
                {
                    Id = quotation.Id,
                    QuotationNumber = quotation.QuotationNumber,
                    Type = quotation.Type,
                    CustomerId = quotation.CustomerId,
                    CustomerName = quotation.Customer?.FullName ?? "N/A",
                    CustomerEmail = quotation.Customer?.Email,
                    CustomerPhone = quotation.Customer?.PhoneNumber,
                    SalesPersonId = quotation.SalesPersonId,
                    SalesPersonName = quotation.SalesPerson?.FullName,
                    QuotationDate = quotation.QuotationDate,
                    ValidUntil = quotation.ValidUntil,
                    SentDate = quotation.SentDate,
                    AcceptedDate = quotation.AcceptedDate,
                    RejectedDate = quotation.RejectedDate,
                    ExpiryDate = quotation.ExpiryDate,
                    Status = quotation.Status,
                    Subtotal = quotation.Subtotal,
                    DiscountAmount = quotation.DiscountAmount,
                    DiscountPercentage = quotation.DiscountPercentage,
                    TaxAmount = quotation.TaxAmount,
                    TaxRate = quotation.TaxRate,
                    ShippingCost = quotation.ShippingCost,
                    TotalAmount = quotation.TotalAmount,
                    CustomerNotes = quotation.CustomerNotes,
                    InternalNotes = quotation.InternalNotes,
                    TermsAndConditions = quotation.TermsAndConditions,
                    PaymentTerms = quotation.PaymentTerms,
                    DeliveryTerms = quotation.DeliveryTerms,
                    DeliveryAddress = quotation.DeliveryAddress,
                    CreatedBy = quotation.CreatedBy,
                    CreatedAt = quotation.CreatedAt,
                    UpdatedBy = quotation.UpdatedBy,
                    UpdatedAt = quotation.UpdatedAt,
                    Items = quotation.Items.Select(i => new QuotationItemViewModel
                    {
                        Id = i.Id,
                        ProductId = i.ProductId,
                        ProductName = i.ProductName,
                        ProductSku = i.ProductSku,
                        ProductDescription = i.ProductDescription,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        DiscountPerUnit = i.DiscountPerUnit,
                        LineDiscountPercentage = i.LineDiscountPercentage,
                        Notes = i.Notes
                    }).ToList(),
                    Histories = quotation.Histories.Select(h => new QuotationHistoryViewModel
                    {
                        Id = h.Id,
                        QuotationId = h.QuotationId,
                        PreviousStatus = h.PreviousStatus,
                        NewStatus = h.NewStatus,
                        ChangeNote = h.ChangeNote,
                        ChangedBy = h.ChangedBy,
                        ChangedAt = h.ChangedAt
                    }).ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing quotation details for ID {QuotationId}", id);
                TempData["Error"] = "An error occurred while loading quotation details.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new CreateQuotationViewModel
            {
                QuotationDate = DateTime.Now,
                ValidUntil = DateTime.Now.AddDays(30),
                Type = QuotationType.Standard,
                TaxRate = 15,
                Items = new List<QuotationItemViewModel>
                {
                    new QuotationItemViewModel { Quantity = 1, UnitPrice = 0 }
                }
            };

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateQuotationViewModel viewModel)
        {
            var (userId, userName) = GetCurrentUser();

            if (viewModel.ValidUntil <= viewModel.QuotationDate)
            {
                ModelState.AddModelError("ValidUntil", "Valid until date must be after quotation date");
            }

            if (viewModel.Items == null || !viewModel.Items.Any() || viewModel.Items.All(i => i.Quantity <= 0 || i.UnitPrice <= 0))
            {
                ModelState.AddModelError("Items", "At least one valid item is required");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    viewModel.Items = viewModel.Items.Where(i => i.Quantity > 0 && (i.ProductId > 0 || !string.IsNullOrEmpty(i.ProductName))).ToList();
                    viewModel.CreatedBy = userName;

                    var newQuotation = await _quotationService.CreateQuotationAsync(viewModel);

                    // Log with safe serialization (only basic info)
                    var logData = new
                    {
                        newQuotation.Id,
                        newQuotation.QuotationNumber,
                        newQuotation.Status,
                        newQuotation.TotalAmount,
                        ItemCount = newQuotation.Items.Count
                    };

                    await _auditLogService.LogCreateAsync(
                        logData, userId, userName, "Quotation", newQuotation.Id.ToString());

                    TempData["Success"] = $"Quotation {newQuotation.QuotationNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = newQuotation.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating quotation");
                    await _auditLogService.LogAsync(
                        userId, userName, "Create", "Quotation", null,
                        $"Failed to create quotation: {ex.Message}",
                        null, null, "Quotations", "Create", false, ex.Message);

                    ModelState.AddModelError("", $"Failed to create quotation: {ex.Message}");
                }
            }

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var quotation = await _quotationService.GetQuotationByIdAsync(id);
                if (quotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                if (quotation.Status != QuotationStatus.Draft)
                {
                    TempData["Error"] = "Only draft quotations can be edited";
                    return RedirectToAction(nameof(Details), new { id });
                }

                var viewModel = new CreateQuotationViewModel
                {
                    Type = quotation.Type,
                    CustomerId = quotation.CustomerId,
                    SalesPersonId = quotation.SalesPersonId,
                    QuotationDate = quotation.QuotationDate,
                    ValidUntil = quotation.ValidUntil,
                    DiscountPercentage = quotation.DiscountPercentage,
                    TaxRate = quotation.TaxRate,
                    ShippingCost = quotation.ShippingCost,
                    CustomerNotes = quotation.CustomerNotes,
                    InternalNotes = quotation.InternalNotes,
                    TermsAndConditions = quotation.TermsAndConditions,
                    PaymentTerms = quotation.PaymentTerms,
                    DeliveryTerms = quotation.DeliveryTerms,
                    DeliveryAddress = quotation.DeliveryAddress,
                    Items = quotation.Items.Select(i => new QuotationItemViewModel
                    {
                        Id = i.Id,
                        ProductId = i.ProductId,
                        ProductName = i.ProductName,
                        ProductSku = i.ProductSku,
                        ProductDescription = i.ProductDescription,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        DiscountPerUnit = i.DiscountPerUnit,
                        LineDiscountPercentage = i.LineDiscountPercentage,
                        Notes = i.Notes
                    }).ToList()
                };

                await LoadCreateDropdowns(viewModel);
                ViewBag.QuotationId = id;
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for quotation {QuotationId}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CreateQuotationViewModel viewModel)
        {
            var (userId, userName) = GetCurrentUser();

            var existingQuotation = await _quotationService.GetQuotationByIdAsync(id);
            if (existingQuotation == null)
            {
                TempData["Error"] = "Quotation not found";
                return RedirectToAction(nameof(Index));
            }

            if (existingQuotation.Status != QuotationStatus.Draft)
            {
                TempData["Error"] = "Only draft quotations can be edited";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (viewModel.ValidUntil <= viewModel.QuotationDate)
            {
                ModelState.AddModelError("ValidUntil", "Valid until date must be after quotation date");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Capture old state for logging
                    var oldState = new
                    {
                        existingQuotation.Id,
                        existingQuotation.QuotationNumber,
                        existingQuotation.Status,
                        existingQuotation.TotalAmount,
                        existingQuotation.ValidUntil,
                        existingQuotation.SalesPersonId
                    };

                    existingQuotation.QuotationDate = viewModel.QuotationDate;
                    existingQuotation.ValidUntil = viewModel.ValidUntil;
                    existingQuotation.SalesPersonId = viewModel.SalesPersonId;
                    existingQuotation.DiscountPercentage = viewModel.DiscountPercentage;
                    existingQuotation.TaxRate = viewModel.TaxRate;
                    existingQuotation.ShippingCost = viewModel.ShippingCost;
                    existingQuotation.CustomerNotes = viewModel.CustomerNotes;
                    existingQuotation.InternalNotes = viewModel.InternalNotes;
                    existingQuotation.TermsAndConditions = viewModel.TermsAndConditions;
                    existingQuotation.PaymentTerms = viewModel.PaymentTerms;
                    existingQuotation.DeliveryTerms = viewModel.DeliveryTerms;
                    existingQuotation.DeliveryAddress = viewModel.DeliveryAddress;
                    existingQuotation.UpdatedBy = userName;

                    await _quotationService.UpdateQuotationAsync(existingQuotation);

                    // Log update with safe objects
                    var newState = new
                    {
                        existingQuotation.Id,
                        existingQuotation.QuotationNumber,
                        existingQuotation.Status,
                        existingQuotation.TotalAmount,
                        existingQuotation.ValidUntil,
                        existingQuotation.SalesPersonId
                    };

                    await _auditLogService.LogUpdateAsync(
                        oldState, newState, userId, userName, "Quotation", id.ToString());

                    TempData["Success"] = "Quotation updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating quotation {QuotationId}", id);
                    await _auditLogService.LogAsync(
                        userId, userName, "Update", "Quotation", id.ToString(),
                        $"Failed to update quotation: {ex.Message}",
                        null, null, "Quotations", "Edit", false, ex.Message);

                    ModelState.AddModelError("", $"Failed to update quotation: {ex.Message}");
                }
            }

            await LoadCreateDropdowns(viewModel);
            ViewBag.QuotationId = id;
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendQuotation(int id)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var oldQuotation = await _quotationService.GetQuotationByIdAsync(id);
                if (oldQuotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                var quotation = await _quotationService.SendQuotationAsync(id);

                // Log status change
                var oldState = new { oldQuotation.Id, oldQuotation.QuotationNumber, oldQuotation.Status };
                var newState = new { quotation.Id, quotation.QuotationNumber, quotation.Status };

                await _auditLogService.LogUpdateAsync(
                    oldState, newState, userId, userName, "Quotation", id.ToString());

                TempData["Success"] = $"Quotation {quotation.QuotationNumber} sent successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending quotation {QuotationId}", id);
                await _auditLogService.LogAsync(
                    userId, userName, "Send", "Quotation", id.ToString(),
                    $"Failed to send quotation: {ex.Message}",
                    null, null, "Quotations", "SendQuotation", false, ex.Message);

                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptQuotation(int id)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var oldQuotation = await _quotationService.GetQuotationByIdAsync(id);
                if (oldQuotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                var quotation = await _quotationService.AcceptQuotationAsync(id);

                var oldState = new { oldQuotation.Id, oldQuotation.QuotationNumber, oldQuotation.Status };
                var newState = new { quotation.Id, quotation.QuotationNumber, quotation.Status };

                await _auditLogService.LogUpdateAsync(
                    oldState, newState, userId, userName, "Quotation", id.ToString());

                TempData["Success"] = $"Quotation {quotation.QuotationNumber} accepted! You can now convert it to an order.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error accepting quotation {QuotationId}", id);
                await _auditLogService.LogAsync(
                    userId, userName, "Accept", "Quotation", id.ToString(),
                    $"Failed to accept quotation: {ex.Message}",
                    null, null, "Quotations", "AcceptQuotation", false, ex.Message);

                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectQuotation(int id, string reason)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var oldQuotation = await _quotationService.GetQuotationByIdAsync(id);
                if (oldQuotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                var quotation = await _quotationService.RejectQuotationAsync(id, reason);

                var oldState = new { oldQuotation.Id, oldQuotation.QuotationNumber, oldQuotation.Status };
                var newState = new { quotation.Id, quotation.QuotationNumber, quotation.Status };

                await _auditLogService.LogUpdateAsync(
                    oldState, newState, userId, userName, "Quotation", id.ToString());

                TempData["Success"] = $"Quotation {quotation.QuotationNumber} rejected.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting quotation {QuotationId}", id);
                await _auditLogService.LogAsync(
                    userId, userName, "Reject", "Quotation", id.ToString(),
                    $"Failed to reject quotation: {ex.Message}",
                    null, null, "Quotations", "RejectQuotation", false, ex.Message);

                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertToOrder(int id, int? cashierId = null)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var oldQuotation = await _quotationService.GetQuotationByIdAsync(id);
                if (oldQuotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                var order = await _quotationService.ConvertToOrderAsync(id, cashierId);

                await _auditLogService.LogAsync(
                    userId, userName, "ConvertToOrder", "Quotation", id.ToString(),
                    $"Quotation {oldQuotation.QuotationNumber} converted to Order #{order.OrderNumber}",
                    null, null, "Quotations", "ConvertToOrder", true, null);

                TempData["Success"] = $"Quotation converted to Order #{order.OrderNumber} successfully!";
                return RedirectToAction("Details", "Orders", new { area = "Admin", id = order.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error converting quotation {QuotationId} to order", id);
                await _auditLogService.LogAsync(
                    userId, userName, "ConvertToOrder", "Quotation", id.ToString(),
                    $"Failed to convert quotation to order: {ex.Message}",
                    null, null, "Quotations", "ConvertToOrder", false, ex.Message);

                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var quotation = await _quotationService.GetQuotationByIdAsync(id);
                if (quotation == null)
                {
                    TempData["Error"] = "Quotation not found";
                    return RedirectToAction(nameof(Index));
                }

                var viewModel = new QuotationDetailsViewModel
                {
                    Id = quotation.Id,
                    QuotationNumber = quotation.QuotationNumber,
                    CustomerName = quotation.Customer?.FullName ?? "N/A",
                    QuotationDate = quotation.QuotationDate,
                    TotalAmount = quotation.TotalAmount,
                    Status = quotation.Status
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for quotation {QuotationId}", id);
                TempData["Error"] = "An error occurred.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var quotation = await _quotationService.GetQuotationByIdAsync(id);
                if (quotation == null)
                {
                    TempData["Error"] = $"Quotation with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                var logData = new
                {
                    quotation.Id,
                    quotation.QuotationNumber,
                    quotation.Status,
                    quotation.TotalAmount
                };

                var result = await _quotationService.SoftDeleteQuotationAsync(id);

                if (result)
                {
                    await _auditLogService.LogDeleteAsync(
                        logData, userId, userName, "Quotation", id.ToString());

                    TempData["Success"] = $"Quotation {quotation.QuotationNumber} deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Failed to delete quotation";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting quotation {QuotationId}", id);
                await _auditLogService.LogAsync(
                    userId, userName, "Delete", "Quotation", id.ToString(),
                    $"Failed to delete quotation: {ex.Message}",
                    null, null, "Quotations", "DeleteConfirmed", false, ex.Message);

                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                await _auditLogService.LogExportAsync(userId, userName, "Quotation", "CSV");

                var excelData = await _quotationService.ExportQuotationsToExcelAsync(fromDate, toDate);
                var fileName = $"Quotations_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                TempData["Success"] = "Quotations exported successfully!";
                return File(excelData, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting quotations");
                await _auditLogService.LogAsync(
                    userId, userName, "Export", "Quotation", null,
                    $"Failed to export quotations: {ex.Message}",
                    null, null, "Quotations", "Export", false, ex.Message);

                TempData["Error"] = "Failed to export quotations.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> PrintQuotation(int id)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                await _auditLogService.LogAsync(
                    userId, userName, "Print", "Quotation", id.ToString(),
                    "Quotation PDF generated", null, null, "Quotations", "PrintQuotation", true, null);

                var pdfData = await _quotationService.GenerateQuotationPdfAsync(id);
                return File(pdfData, "application/pdf", $"Quotation_{id}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate PDF for quotation {QuotationId}", id);
                await _auditLogService.LogAsync(
                    userId, userName, "Print", "Quotation", id.ToString(),
                    $"Failed to generate PDF: {ex.Message}",
                    null, null, "Quotations", "PrintQuotation", false, ex.Message);

                TempData["Error"] = $"Failed to generate PDF: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        public async Task<IActionResult> Statistics(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var (userId, userName) = GetCurrentUser();
                var stats = await _quotationService.GetQuotationStatisticsAsync(fromDate, toDate);

                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

                await _auditLogService.LogViewAsync(userId, userName, "QuotationStatistics");

                return View(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quotation statistics");
                TempData["Error"] = "An error occurred while loading statistics.";
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            try
            {
                var product = await _productService.GetByIdAsync(productId);
                if (product == null)
                    return Json(new { success = false });

                return Json(new { success = true, price = product.Price, name = product.Name, sku = product.Sku });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product price for {ProductId}", productId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetQuotationTotals(int quotationId)
        {
            try
            {
                var total = await _quotationService.CalculateQuotationTotalAsync(quotationId);
                return Json(new { success = true, total = total });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating total for quotation {QuotationId}", quotationId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        private async Task LoadCreateDropdowns(CreateQuotationViewModel viewModel)
        {
            try
            {
                var customers = await _customerService.GetCustomersSelectList();
                viewModel.Customers = new SelectList(customers, "Id", "FullName", viewModel.CustomerId);

                var salesPersons = await _employeeService.GetAllAsync();
                viewModel.SalesPersons = new SelectList(salesPersons, "Id", "FullName", viewModel.SalesPersonId);

                var products = await _productService.GetProductsForDropdownAsync();
                viewModel.Products = new SelectList(products, "Id", "DisplayText");

                var productPrices = new Dictionary<string, decimal>();
                foreach (var product in products)
                {
                    if (!productPrices.ContainsKey(product.Id.ToString()))
                        productPrices.Add(product.Id.ToString(), product.Price);
                }
                ViewBag.ProductPrices = productPrices;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create dropdowns");
                throw;
            }
        }
    }
}