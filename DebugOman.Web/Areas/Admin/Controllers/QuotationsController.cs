using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Quotations;
using DebugOman.Domain.Entities;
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

        public QuotationsController(
            IQuotationService quotationService,
            IProductCoreService productService,
            ICustomerService customerService,
            IEmployeeService employeeService,
            IAuditLogService auditLogService)
        {
            _quotationService = quotationService;
            _productService = productService;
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

        // ========================
        // Quotations Views
        // ========================

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, QuotationStatus? status)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var quotations = await _quotationService.GetAllQuotationsAsync(fromDate, toDate, status);
            var stats = await _quotationService.GetQuotationStatisticsAsync(fromDate, toDate);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedStatus = status;
            ViewBag.StatusList = Enum.GetValues(typeof(QuotationStatus));
            ViewBag.Statistics = stats;
            ViewBag.StatusColors = GetStatusColors();

            await _auditLogService.LogViewAsync(userId, userName, "Quotations", null);

            return View(quotations);
        }

        public async Task<IActionResult> Details(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var quotation = await _quotationService.GetQuotationByIdAsync(id);

            if (quotation == null)
                return NotFound();

            var items = await _quotationService.GetQuotationItemsAsync(id);
            var history = await _quotationService.GetQuotationHistoryAsync(id);

            ViewBag.Items = items;
            ViewBag.History = history;
            ViewBag.StatusColors = GetStatusColors();
            ViewBag.AllowedTransitions = GetAllowedTransitions(quotation.Status);

            await _auditLogService.LogViewAsync(userId, userName, "Quotation", id.ToString());

            return View(quotation);
        }

        // ========================
        // Create Quotation
        // ========================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new CreateQuotationViewModel
            {
                QuotationDate = DateTime.Now,
                ValidUntil = DateTime.Now.AddDays(30),
                Type = QuotationType.Standard,
                TaxRate = 15,
                Items = new List<QuotationItemViewModel>()
            };

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }

        // DebugOman.Web/Areas/Admin/Controllers/QuotationsController.cs (الجزء المعدل فقط)

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateQuotationViewModel viewModel)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            ModelState.Remove("Customers");
            ModelState.Remove("Products");
            ModelState.Remove("SalesPersons");

            if (ModelState.IsValid)
            {
                try
                {
                    if (viewModel.Items == null || !viewModel.Items.Any() || viewModel.Items.All(x => x.ProductId == 0 && string.IsNullOrEmpty(x.ProductName)))
                    {
                        ModelState.AddModelError("", "At least one product is required");
                        await LoadCreateDropdowns(viewModel);
                        return View(viewModel);
                    }

                    var validItems = viewModel.Items.Where(x => (x.ProductId > 0 || !string.IsNullOrEmpty(x.ProductName)) && x.Quantity > 0).ToList();
                    if (!validItems.Any())
                    {
                        ModelState.AddModelError("", "Please add at least one valid product");
                        await LoadCreateDropdowns(viewModel);
                        return View(viewModel);
                    }

                    viewModel.Items = validItems;
                    viewModel.CreatedBy = userName;  // ✅ إضافة اسم المنشئ

                    var newQuotation = await _quotationService.CreateQuotationFromViewModelAsync(viewModel);

                    await _auditLogService.LogCreateAsync(newQuotation, userId, userName, "Quotation", newQuotation.Id.ToString());

                    TempData["Success"] = $"Quotation {newQuotation.QuotationNumber} created successfully!";
                    return RedirectToAction(nameof(Details), new { id = newQuotation.Id });
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Create", "Quotation", null,
                        "Failed to create quotation", null, null, "Quotations", "Create", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadCreateDropdowns(viewModel);
            return View(viewModel);
        }
        // ========================
        // Edit Quotation
        // ========================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var quotation = await _quotationService.GetQuotationByIdAsync(id);
            if (quotation == null)
                return NotFound();

            if (quotation.Status != QuotationStatus.Draft)
            {
                TempData["Error"] = $"Cannot edit quotation with status: {quotation.Status}";
                return RedirectToAction(nameof(Details), new { id });
            }

            var viewModel = new EditQuotationViewModel
            {
                Id = quotation.Id,
                QuotationNumber = quotation.QuotationNumber,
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
                DeliveryAddress = quotation.DeliveryAddress
            };

            var items = await _quotationService.GetQuotationItemsAsync(id);
            viewModel.Items = items.Select(i => new QuotationItemViewModel
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                ProductSku = i.ProductSku,
                ProductDescription = i.ProductDescription,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                DiscountPerUnit = i.DiscountPerUnit,
                LineDiscountPercentage = i.LineDiscountPercentage,
                Notes = i.Notes
            }).ToList();

            await LoadEditDropdowns(viewModel);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditQuotationViewModel viewModel)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (id != viewModel.Id)
                return NotFound();

            ModelState.Remove("Customers");
            ModelState.Remove("Products");
            ModelState.Remove("SalesPersons");

            if (ModelState.IsValid)
            {
                try
                {
                    await _quotationService.UpdateQuotationAsync(new Quotation
                    {
                        Id = viewModel.Id,
                        Type = viewModel.Type,
                        CustomerId = viewModel.CustomerId,
                        SalesPersonId = viewModel.SalesPersonId,
                        ValidUntil = viewModel.ValidUntil,
                        DiscountPercentage = viewModel.DiscountPercentage,
                        TaxRate = viewModel.TaxRate,
                        ShippingCost = viewModel.ShippingCost,
                        CustomerNotes = viewModel.CustomerNotes,
                        InternalNotes = viewModel.InternalNotes,
                        TermsAndConditions = viewModel.TermsAndConditions,
                        PaymentTerms = viewModel.PaymentTerms,
                        DeliveryTerms = viewModel.DeliveryTerms,
                        DeliveryAddress = viewModel.DeliveryAddress,
                        UpdatedBy = userName
                    });

                    //await _auditLogService.LogUpdateAsync(viewModel, userId, userName, "Quotation", id.ToString());

                    TempData["Success"] = "Quotation updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await LoadEditDropdowns(viewModel);
            return View(viewModel);
        }

        // ========================
        // Items Management (AJAX)
        // ========================

        [HttpPost]
        public async Task<IActionResult> AddItem(int quotationId, [FromBody] QuotationItemViewModel item)
        {
            try
            {
                var newItem = new QuotationItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    ProductSku = item.ProductSku,
                    ProductDescription = item.ProductDescription,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    DiscountPerUnit = item.DiscountPerUnit,
                    LineDiscountPercentage = item.LineDiscountPercentage,
                    Notes = item.Notes
                };

                var addedItem = await _quotationService.AddQuotationItemAsync(quotationId, newItem);

                return Json(new { success = true, item = addedItem, total = addedItem.TotalPrice });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveItem(int itemId)
        {
            try
            {
                var result = await _quotationService.RemoveQuotationItemAsync(itemId);
                return Json(new { success = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateItem([FromBody] QuotationItemViewModel item)
        {
            try
            {
                var updatedItem = new QuotationItem
                {
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    DiscountPerUnit = item.DiscountPerUnit,
                    LineDiscountPercentage = item.LineDiscountPercentage,
                    Notes = item.Notes
                };

                var result = await _quotationService.UpdateQuotationItemAsync(updatedItem);
                return Json(new { success = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Status Actions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendQuotation(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var quotation = await _quotationService.SendQuotationAsync(id);
                await _auditLogService.LogAsync(userId, userName, "SendQuotation", "Quotation", id.ToString(),
                    $"Quotation {quotation.QuotationNumber} sent to customer", null, null, "Quotations", "SendQuotation", true, null);
                TempData["Success"] = "Quotation sent successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptQuotation(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var quotation = await _quotationService.AcceptQuotationAsync(id);
                await _auditLogService.LogAsync(userId, userName, "AcceptQuotation", "Quotation", id.ToString(),
                    $"Quotation {quotation.QuotationNumber} accepted by customer", null, null, "Quotations", "AcceptQuotation", true, null);
                TempData["Success"] = "Quotation accepted! You can now convert it to an order.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectQuotation(int id, string reason)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var quotation = await _quotationService.RejectQuotationAsync(id, reason);
                await _auditLogService.LogAsync(userId, userName, "RejectQuotation", "Quotation", id.ToString(),
                    $"Quotation {quotation.QuotationNumber} rejected. Reason: {reason}", null, null, "Quotations", "RejectQuotation", true, null);
                TempData["Success"] = "Quotation rejected.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ========================
        // Convert to Order
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertToOrder(int id, int? cashierId = null)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var order = await _quotationService.ConvertToOrderAsync(id, cashierId);
                await _auditLogService.LogAsync(userId, userName, "ConvertToOrder", "Quotation", id.ToString(),
                    $"Quotation converted to Order {order.OrderNumber}", null, null, "Quotations", "ConvertToOrder", true, null);
                TempData["Success"] = $"Quotation converted to Order {order.OrderNumber} successfully!";
                return RedirectToAction("Details", "Orders", new { area = "Admin", id = order.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ========================
        // Delete Quotation
        // ========================

        public async Task<IActionResult> Delete(int id)
        {
            var quotation = await _quotationService.GetQuotationByIdAsync(id);
            if (quotation == null)
                return NotFound();

            return View(quotation);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var quotation = await _quotationService.GetQuotationByIdAsync(id);
                var result = await _quotationService.SoftDeleteQuotationAsync(id);

                if (result)
                {
                    await _auditLogService.LogDeleteAsync(quotation, userId, userName, "Quotation", id.ToString());
                    TempData["Success"] = $"Quotation {quotation?.QuotationNumber} deleted successfully!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Export & Reports
        // ========================

        [HttpPost]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var excelData = await _quotationService.ExportQuotationsToExcelAsync(fromDate, toDate);
            await _auditLogService.LogExportAsync(userId, userName, "Quotations", "CSV");
            return File(excelData, "text/csv", $"Quotations_{DateTime.Now:yyyyMMdd}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> PrintQuotation(int id)
        {
            var pdfData = await _quotationService.GenerateQuotationPdfAsync(id);
            return File(pdfData, "application/pdf", $"Quotation_{id}.pdf");
        }

        public async Task<IActionResult> Statistics()
        {
            var stats = await _quotationService.GetQuotationStatisticsAsync();
            return View(stats);
        }

        // ========================
        // AJAX Helpers
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);
            if (product == null)
                return Json(new { success = false });

            return Json(new { success = true, price = product.Price, name = product.Name, sku = product.Sku });
        }

        [HttpGet]
        public async Task<IActionResult> GetQuotationTotals(int quotationId)
        {
            var total = await _quotationService.CalculateQuotationTotalAsync(quotationId);
            return Json(new { success = true, total = total });
        }

        // ========================
        // Private Helpers
        // ========================

        private async Task LoadCreateDropdowns(CreateQuotationViewModel viewModel)
        {
            var customers = await _customerService.GetCategoriesSelectList();
            viewModel.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == viewModel.CustomerId
            }).ToList();
            viewModel.Customers.Insert(0, new SelectListItem { Value = "", Text = "-- Select Customer --" });

            var products = await _productService.GetAllAsync();
            viewModel.Products = products.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} - {p.Price.ToString("C")}"
            }).ToList();

            var salesPersons = await _employeeService.GetActiveEmployeesAsync();
            viewModel.SalesPersons = salesPersons.Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = e.FullName,
                Selected = e.Id == viewModel.SalesPersonId
            }).ToList();
            viewModel.SalesPersons.Insert(0, new SelectListItem { Value = "", Text = "-- Select Sales Person --" });

            var productPricesDict = products.ToDictionary(p => p.Id.ToString(), p => p.Price);
            ViewBag.ProductPrices = productPricesDict;
        }

        private async Task LoadEditDropdowns(EditQuotationViewModel viewModel)
        {
            var customers = await _customerService.GetCategoriesSelectList();
            viewModel.Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.FullName,
                Selected = c.Id == viewModel.CustomerId
            }).ToList();

            var salesPersons = await _employeeService.GetActiveEmployeesAsync();
            viewModel.SalesPersons = salesPersons.Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = e.FullName,
                Selected = e.Id == viewModel.SalesPersonId
            }).ToList();
            viewModel.SalesPersons.Insert(0, new SelectListItem { Value = "", Text = "-- Select Sales Person --" });
        }

        private Dictionary<QuotationStatus, string> GetStatusColors()
        {
            return new Dictionary<QuotationStatus, string>
            {
                { QuotationStatus.Draft, "secondary" },
                { QuotationStatus.Sent, "info" },
                { QuotationStatus.Viewed, "primary" },
                { QuotationStatus.Negotiating, "warning" },
                { QuotationStatus.Accepted, "success" },
                { QuotationStatus.Rejected, "danger" },
                { QuotationStatus.Expired, "dark" },
                { QuotationStatus.Converted, "success" },
                { QuotationStatus.Cancelled, "danger" }
            };
        }

        private List<QuotationStatus> GetAllowedTransitions(QuotationStatus currentStatus)
        {
            return currentStatus switch
            {
                QuotationStatus.Draft => new List<QuotationStatus> { QuotationStatus.Sent, QuotationStatus.Cancelled },
                QuotationStatus.Sent => new List<QuotationStatus> { QuotationStatus.Viewed, QuotationStatus.Negotiating, QuotationStatus.Accepted, QuotationStatus.Rejected, QuotationStatus.Expired, QuotationStatus.Cancelled },
                QuotationStatus.Viewed => new List<QuotationStatus> { QuotationStatus.Negotiating, QuotationStatus.Accepted, QuotationStatus.Rejected, QuotationStatus.Cancelled },
                QuotationStatus.Negotiating => new List<QuotationStatus> { QuotationStatus.Sent, QuotationStatus.Accepted, QuotationStatus.Rejected, QuotationStatus.Cancelled },
                QuotationStatus.Accepted => new List<QuotationStatus> { QuotationStatus.Converted, QuotationStatus.Cancelled },
                _ => new List<QuotationStatus>()
            };
        }
    }


}