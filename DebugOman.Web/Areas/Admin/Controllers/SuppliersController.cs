using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using DebugOman.Domain.Entities;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Suppliers;
using System.Text.Json;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class SuppliersController : Controller
    {
        private readonly ISupplierService _supplierService;
        private readonly ISupplierProductService _supplierProductService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<SuppliersController> _logger;

        public SuppliersController(
            ISupplierService supplierService,
            ISupplierProductService supplierProductService,
            IAuditLogService auditLogService,
            ILogger<SuppliersController> logger)
        {
            _supplierService = supplierService ?? throw new ArgumentNullException(nameof(supplierService));
            _supplierProductService = supplierProductService ?? throw new ArgumentNullException(nameof(supplierProductService));
            _auditLogService = auditLogService ?? throw new ArgumentNullException(nameof(auditLogService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // Helper methods to get current user info
        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

        // GET: Admin/Suppliers
        public async Task<IActionResult> Index(string search = "", string sort = "name", int page = 1, int pageSize = 10)
        {
            try
            {
                var suppliers = await GetFilteredSuppliers(search);

                // Apply sorting
                suppliers = ApplySorting(suppliers, sort);

                // Apply pagination
                var totalCount = suppliers.Count();
                var pagedSuppliers = suppliers.Skip((page - 1) * pageSize).Take(pageSize);

                ViewBag.SearchTerm = search;
                ViewBag.CurrentSort = sort;
                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
                ViewBag.PageSize = pageSize;
                ViewBag.TotalCount = totalCount;

                // تسجيل عملية عرض قائمة الموردين
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    null
                );

                return View(pagedSuppliers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading suppliers index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Supplier", null,
                    $"Failed to load suppliers list: {ex.Message}", null, null,
                    "Suppliers", "Index", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading suppliers list.";
                return View(new List<Supplier>());
            }
        }

        // GET: Admin/Suppliers/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0) return BadRequest();

            try
            {
                var supplier = await _supplierService.GetByIdAsync(id);
                if (supplier == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Supplier", id.ToString(),
                        $"Supplier with ID {id} not found", null, null,
                        "Suppliers", "Details", false, "Supplier not found"
                    );
                    return NotFound();
                }

                var products = await _supplierProductService.GetSupplierProductsAsync(id);

                var vm = new SupplierDetailsViewModel
                {
                    Id = supplier.Id,
                    Name = supplier.Name,
                    Email = supplier.Email,
                    Phone = supplier.Phone,
                    Address = supplier.Address,
                    IsActive = supplier.IsActive,
                    Rating = supplier.Rating,
                    DelayCount = supplier.DelayCount,
                    CreatedAt = supplier.CreatedAt,
                    UpdatedAt = supplier.UpdatedAt,
                    Products = products.Select(p => new ProductSupplierItemViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.Product?.Name,
                        Sku = p.Product?.Sku,
                        PurchasePrice = p.PurchasePrice,
                        MinimumOrderQuantity = p.MinimumOrderQuantity,
                        LeadTimeDays = p.LeadTimeDays,
                        IsPrimary = p.IsPrimary,
                        CreatedAt = p.CreatedAt
                    }).ToList(),
                    TotalProducts = products.Count(),
                    AveragePurchasePrice = products.Any() ? products.Average(p => p.PurchasePrice) : 0,
                    PrimaryProductsCount = products.Count(p => p.IsPrimary)
                };

                // تسجيل عملية عرض تفاصيل المورد
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    id.ToString()
                );

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing supplier details for ID {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Supplier", id.ToString(),
                    $"Failed to load supplier details: {ex.Message}", null, null,
                    "Suppliers", "Details", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading supplier details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/Suppliers/Create
        public IActionResult Create()
        {
            return View(new CreateSupplierViewModel { IsActive = true });
        }

        // POST: Admin/Suppliers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateSupplierViewModel supplier)
        {
            if (!ModelState.IsValid)
                return View(supplier);

            try
            {
                var created = await _supplierService.CreateAsync(supplier);

                // تسجيل عملية إنشاء المورد
                await _auditLogService.LogCreateAsync(
                    created,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    created.Id.ToString()
                );

                TempData["Success"] = $"Supplier '{created.Name}' created successfully!";
                _logger.LogInformation("Supplier created successfully by {User}", GetCurrentUserName());
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Create", "Supplier", null,
                    $"Validation failed while creating supplier: {ex.Message}",
                    JsonSerializer.Serialize(supplier), null,
                    "Suppliers", "Create", false, ex.Message
                );
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating supplier");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Create", "Supplier", null,
                    $"Failed to create supplier: {ex.Message}",
                    JsonSerializer.Serialize(supplier), null,
                    "Suppliers", "Create", false, ex.Message
                );
                ModelState.AddModelError("", "An error occurred while creating the supplier. Please try again.");
            }

            return View(supplier);
        }

        // GET: Admin/Suppliers/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id <= 0)
                return NotFound();

            try
            {
                var supplier = await _supplierService.GetByIdAsync(id.Value);
                if (supplier == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Supplier", id.ToString(),
                        $"Supplier with ID {id} not found for editing", null, null,
                        "Suppliers", "Edit", false, "Supplier not found"
                    );
                    return NotFound();
                }

                var vm = new UpdateSupplierViewModel
                {
                    Id = supplier.Id,
                    Name = supplier.Name,
                    ContactEmail = supplier.Email,
                    ContactPhone = supplier.Phone,
                    Address = supplier.Address,
                    IsActive = supplier.IsActive,
                    Rating = supplier.Rating,
                    DelayCount = supplier.DelayCount,
                    ProductSuppliersCount = supplier.ProductSuppliers?.Count ?? 0
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Supplier", id.ToString(),
                    $"Failed to load edit form: {ex.Message}", null, null,
                    "Suppliers", "Edit", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Suppliers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UpdateSupplierViewModel supplier)
        {
            if (id != supplier.Id)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Supplier", id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({supplier.Id})", null, null,
                    "Suppliers", "Edit", false, "ID mismatch"
                );
                return NotFound();
            }

            if (!ModelState.IsValid)
                return View(supplier);

            try
            {
                var oldSupplier = await _supplierService.GetByIdAsync(id);

                await _supplierService.UpdateAsync(supplier);

                var newSupplier = await _supplierService.GetByIdAsync(id);

                // تسجيل عملية تحديث المورد
                await _auditLogService.LogUpdateAsync(
                    oldSupplier,
                    newSupplier,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    id.ToString()
                );

                TempData["Success"] = $"Supplier '{supplier.Name}' updated successfully!";
                _logger.LogInformation("Supplier updated successfully by {User}", GetCurrentUserName());
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Supplier", id.ToString(),
                    $"Invalid operation while updating supplier: {ex.Message}",
                    JsonSerializer.Serialize(supplier), null,
                    "Suppliers", "Edit", false, ex.Message
                );
                ModelState.AddModelError("", ex.Message);
            }
            catch (ArgumentException ex)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Supplier", id.ToString(),
                    $"Validation failed while updating supplier: {ex.Message}",
                    JsonSerializer.Serialize(supplier), null,
                    "Suppliers", "Edit", false, ex.Message
                );
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Supplier", id.ToString(),
                    $"Failed to update supplier: {ex.Message}",
                    JsonSerializer.Serialize(supplier), null,
                    "Suppliers", "Edit", false, ex.Message
                );
                ModelState.AddModelError("", "An error occurred while updating the supplier. Please try again.");
            }

            return View(supplier);
        }

        // GET: Admin/Suppliers/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id <= 0)
                return NotFound();

            try
            {
                var supplier = await _supplierService.GetByIdAsync(id.Value);
                if (supplier == null)
                {
                    TempData["Error"] = "Supplier not found.";
                    return NotFound();
                }

                var products = await _supplierProductService.GetSupplierProductsAsync(id.Value);
                ViewBag.HasProducts = products.Any();
                ViewBag.ProductsCount = products.Count();

                return View(supplier);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Supplier", id.ToString(),
                    $"Failed to load delete confirmation: {ex.Message}", null, null,
                    "Suppliers", "Delete", false, ex.Message
                );
                TempData["Error"] = "An error occurred.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Suppliers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var supplier = await _supplierService.GetByIdAsync(id);
                if (supplier == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "Supplier", id.ToString(),
                        $"Attempted to delete non-existent supplier with ID {id}", null, null,
                        "Suppliers", "DeleteConfirmed", false, "Supplier not found"
                    );
                    TempData["Error"] = $"Supplier with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                var hasProducts = (await _supplierProductService.GetSupplierProductsAsync(id)).Any();

                if (hasProducts)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "Supplier", id.ToString(),
                        $"Cannot delete supplier with associated products", null, null,
                        "Suppliers", "DeleteConfirmed", false, "Supplier has products"
                    );
                    TempData["Error"] = "Cannot delete supplier because it has associated products. Please remove product associations first.";
                    return RedirectToAction(nameof(Delete), new { id });
                }

                // تسجيل عملية حذف المورد (Soft Delete)
                await _auditLogService.LogDeleteAsync(
                    supplier,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    id.ToString()
                );

                await _supplierService.DeleteAsync(id);

                TempData["Success"] = $"Supplier '{supplier.Name}' deleted successfully!";
                _logger.LogWarning("Supplier deleted by {User}: {SupplierId}", GetCurrentUserName(), id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "Supplier", id.ToString(),
                    $"Failed to delete supplier: {ex.Message}", null, null,
                    "Suppliers", "DeleteConfirmed", false, ex.Message
                );
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Suppliers/ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var oldSupplier = await _supplierService.GetByIdAsync(id);
                if (oldSupplier == null)
                {
                    return Json(new { success = false, error = "Supplier not found" });
                }

                await _supplierService.ToggleStatusAsync(id);

                var newSupplier = await _supplierService.GetByIdAsync(id);

                // تسجيل عملية تغيير حالة المورد
                await _auditLogService.LogUpdateAsync(
                    oldSupplier,
                    newSupplier,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "ToggleStatus", "Supplier", id.ToString(),
                    $"Supplier status changed from {(oldSupplier.IsActive ? "Active" : "Inactive")} to {(newSupplier?.IsActive == true ? "Active" : "Inactive")}",
                    null, null,
                    "Suppliers", "ToggleStatus", true, null
                );

                return Json(new { success = true, isActive = newSupplier?.IsActive });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling supplier status {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "ToggleStatus", "Supplier", id.ToString(),
                    $"Failed to toggle supplier status: {ex.Message}", null, null,
                    "Suppliers", "ToggleStatus", false, ex.Message
                );
                return Json(new { success = false, error = ex.Message });
            }
        }

        // GET: Admin/Suppliers/Products/5
        public async Task<IActionResult> Products(int id)
        {
            if (id <= 0) return BadRequest();

            try
            {
                var supplier = await _supplierService.GetByIdAsync(id);
                if (supplier == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "SupplierProducts", id.ToString(),
                        $"Supplier with ID {id} not found", null, null,
                        "Suppliers", "Products", false, "Supplier not found"
                    );
                    return NotFound();
                }

                var products = await _supplierProductService.GetSupplierProductsAsync(id);

                var vm = new SupplierProductsViewModel
                {
                    SupplierId = supplier.Id,
                    SupplierName = supplier.Name,
                    Products = products.Select(p => new ProductSupplierItemViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.Product?.Name,
                        Sku = p.Product?.Sku,
                        PurchasePrice = p.PurchasePrice,
                        MinimumOrderQuantity = p.MinimumOrderQuantity,
                        LeadTimeDays = p.LeadTimeDays,
                        IsPrimary = p.IsPrimary,
                        CreatedAt = p.CreatedAt
                    }).ToList()
                };

                // تسجيل عملية عرض منتجات المورد
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "SupplierProducts",
                    id.ToString()
                );

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing products for supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "SupplierProducts", id.ToString(),
                    $"Failed to load supplier products: {ex.Message}", null, null,
                    "Suppliers", "Products", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading products.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: Admin/Suppliers/TopRated
        public async Task<IActionResult> TopRated(int count = 10)
        {
            try
            {
                count = Math.Clamp(count, 1, 50);
                var suppliers = await _supplierService.GetTopRatedSuppliersAsync(count);
                ViewBag.TopCount = count;

                // تسجيل عملية عرض أفضل الموردين
                await _auditLogService.LogExportAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "TopRatedSuppliers",
                    "View"
                );

                return View(suppliers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading top rated suppliers");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "TopRatedSuppliers", null,
                    $"Failed to load top rated suppliers: {ex.Message}", null, null,
                    "Suppliers", "TopRated", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading top rated suppliers.";
                return View(new List<Supplier>());
            }
        }

        // GET: Admin/Suppliers/Active
        public async Task<IActionResult> Active()
        {
            try
            {
                var suppliers = await _supplierService.GetActiveSuppliersAsync();
                ViewBag.SearchTerm = "";
                ViewBag.CurrentSort = "name";

                // تسجيل عملية عرض الموردين النشطين
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "ActiveSuppliers",
                    null
                );

                return View("Index", suppliers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading active suppliers");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "ActiveSuppliers", null,
                    $"Failed to load active suppliers: {ex.Message}", null, null,
                    "Suppliers", "Active", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading active suppliers.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Suppliers/UpdateRating
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRating(int id, decimal rating)
        {
            try
            {
                var oldSupplier = await _supplierService.GetByIdAsync(id);
                if (oldSupplier == null)
                {
                    return Json(new { success = false, error = "Supplier not found" });
                }

                await _supplierService.UpdateSupplierRatingAsync(id, rating);

                var newSupplier = await _supplierService.GetByIdAsync(id);

                // تسجيل عملية تحديث التقييم
                await _auditLogService.LogUpdateAsync(
                    oldSupplier,
                    newSupplier,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "UpdateRating", "Supplier", id.ToString(),
                    $"Supplier rating updated from {oldSupplier.Rating} to {rating}", null, null,
                    "Suppliers", "UpdateRating", true, null
                );

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating rating for supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "UpdateRating", "Supplier", id.ToString(),
                    $"Failed to update rating: {ex.Message}", null, null,
                    "Suppliers", "UpdateRating", false, ex.Message
                );
                return Json(new { success = false, error = ex.Message });
            }
        }

        // POST: Admin/Suppliers/IncrementDelay
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IncrementDelay(int id)
        {
            try
            {
                var oldSupplier = await _supplierService.GetByIdAsync(id);
                if (oldSupplier == null)
                {
                    return Json(new { success = false, error = "Supplier not found" });
                }

                await _supplierService.IncrementDelayCountAsync(id);

                var newSupplier = await _supplierService.GetByIdAsync(id);

                // تسجيل عملية زيادة التأخير
                await _auditLogService.LogUpdateAsync(
                    oldSupplier,
                    newSupplier,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "IncrementDelay", "Supplier", id.ToString(),
                    $"Supplier delay count incremented from {oldSupplier.DelayCount} to {(newSupplier?.DelayCount ?? oldSupplier.DelayCount + 1)}",
                    null, null,
                    "Suppliers", "IncrementDelay", true, null
                );

                return Json(new { success = true, delayCount = newSupplier?.DelayCount, rating = newSupplier?.Rating });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing delay for supplier {SupplierId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "IncrementDelay", "Supplier", id.ToString(),
                    $"Failed to increment delay: {ex.Message}", null, null,
                    "Suppliers", "IncrementDelay", false, ex.Message
                );
                return Json(new { success = false, error = ex.Message });
            }
        }

        // Export to Excel
        public async Task<IActionResult> Export(string search = "")
        {
            try
            {
                var suppliers = await GetFilteredSuppliers(search);

                // تسجيل عملية التصدير
                await _auditLogService.LogExportAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Supplier",
                    "CSV"
                );

                // Create CSV content
                var csv = new System.Text.StringBuilder();
                csv.AppendLine("ID,Name,Email,Phone,Address,Rating,Delay Count,Is Active,Created Date,Updated Date");

                foreach (var supplier in suppliers)
                {
                    csv.AppendLine($"\"{supplier.Id}\",\"{EscapeCsv(supplier.Name)}\",\"{EscapeCsv(supplier.Email)}\",\"{EscapeCsv(supplier.Phone)}\",\"{EscapeCsv(supplier.Address)}\",{supplier.Rating},{supplier.DelayCount},{supplier.IsActive},\"{supplier.CreatedAt:yyyy-MM-dd HH:mm}\",\"{(supplier.UpdatedAt.HasValue ? supplier.UpdatedAt.Value.ToString("yyyy-MM-dd HH:mm") : "")}\"");
                }

                var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
                TempData["Success"] = "Suppliers exported successfully!";
                return File(bytes, "text/csv", $"Suppliers_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting suppliers");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Export", "Supplier", null,
                    $"Failed to export suppliers: {ex.Message}", null, null,
                    "Suppliers", "Export", false, ex.Message
                );
                TempData["Error"] = "Failed to export suppliers.";
                return RedirectToAction(nameof(Index));
            }
        }

        #region Private Helper Methods

        private async Task<IEnumerable<Supplier>> GetFilteredSuppliers(string search)
        {
            if (!string.IsNullOrWhiteSpace(search))
                return await _supplierService.SearchAsync(search);

            return await _supplierService.GetAllAsync();
        }

        private IEnumerable<Supplier> ApplySorting(IEnumerable<Supplier> suppliers, string sort)
        {
            return sort switch
            {
                "name_desc" => suppliers.OrderByDescending(s => s.Name),
                "rating" or "rating_desc" => suppliers.OrderByDescending(s => s.Rating),
                "delay" => suppliers.OrderByDescending(s => s.DelayCount),
                "active" => suppliers.OrderBy(s => !s.IsActive),
                "newest" => suppliers.OrderByDescending(s => s.CreatedAt),
                "oldest" => suppliers.OrderBy(s => s.CreatedAt),
                _ => suppliers.OrderBy(s => s.Name)
            };
        }

        private string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                return value.Replace("\"", "\"\"");
            return value;
        }

        #endregion
    }
}