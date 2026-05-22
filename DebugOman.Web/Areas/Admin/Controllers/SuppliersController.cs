using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using DebugOman.Domain.Entities;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Suppliers;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class SuppliersController : Controller
    {
        private readonly ISupplierService _supplierService;
        private readonly IProductSupplierService _productSupplierService;
        private readonly ILogger<SuppliersController> _logger;

        public SuppliersController(
            ISupplierService supplierService,
            IProductSupplierService productSupplierService,
            ILogger<SuppliersController> logger)
        {
            _supplierService = supplierService;
            _productSupplierService = productSupplierService;
            _logger = logger;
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


                return View(pagedSuppliers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading suppliers index");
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
                    return NotFound();
                }

                var products = await _productSupplierService.GetProductSuppliersAsync(id);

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

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing supplier details for ID {SupplierId}", id);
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

                TempData["Success"] = $"Supplier '{created.Name}' created successfully!";
                _logger.LogInformation("Supplier created successfully by {User}", GetCurrentUserName());
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating supplier");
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
                return NotFound();
            }

            if (!ModelState.IsValid)
                return View(supplier);

            try
            {
                var oldSupplier = await _supplierService.GetByIdAsync(id);

                await _supplierService.UpdateAsync(supplier);

                var newSupplier = await _supplierService.GetByIdAsync(id);

                TempData["Success"] = $"Supplier '{supplier.Name}' updated successfully!";
                _logger.LogInformation("Supplier updated successfully by {User}", GetCurrentUserName());
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating supplier {SupplierId}", id);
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

                var products = await _productSupplierService.GetProductSuppliersAsync(id.Value);
                ViewBag.HasProducts = products.Any();
                ViewBag.ProductsCount = products.Count();

                return View(supplier);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for supplier {SupplierId}", id);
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
                    TempData["Error"] = $"Supplier with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                var hasProducts = (await _productSupplierService.GetProductSuppliersAsync(id)).Any();

                if (hasProducts)
                {
                    TempData["Error"] = "Cannot delete supplier because it has associated products. Please remove product associations first.";
                    return RedirectToAction(nameof(Delete), new { id });
                }
                await _supplierService.DeleteAsync(id);

                TempData["Success"] = $"Supplier '{supplier.Name}' deleted successfully!";
                _logger.LogWarning("Supplier deleted by {User}: {SupplierId}", GetCurrentUserName(), id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting supplier {SupplierId}", id);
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
                return Json(new { success = true, isActive = newSupplier?.IsActive });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling supplier status {SupplierId}", id);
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
                    return NotFound();
                }

                var products = await _productSupplierService.GetProductSuppliersAsync(id);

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
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing products for supplier {SupplierId}", id);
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
                return View(suppliers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading top rated suppliers");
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
                return View("Index", suppliers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading active suppliers");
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

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating rating for supplier {SupplierId}", id);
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
                return Json(new { success = true, delayCount = newSupplier?.DelayCount, rating = newSupplier?.Rating });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing delay for supplier {SupplierId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        // Export to Excel
        public async Task<IActionResult> Export(string search = "")
        {
            try
            {
                var suppliers = await GetFilteredSuppliers(search);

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