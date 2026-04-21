using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Application.Interfaces;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SuppliersController : Controller
    {
        private readonly ISupplierService _supplierService;
        private readonly ISupplierProductService _supplierProductService;

        public SuppliersController(
            ISupplierService supplierService,
            ISupplierProductService supplierProductService)
        {
            _supplierService = supplierService;
            _supplierProductService = supplierProductService;
        }

        // GET: Admin/Suppliers
        public async Task<IActionResult> Index(string search = "", string sort = "name")
        {
            IEnumerable<Supplier> suppliers;

            if (!string.IsNullOrWhiteSpace(search))
            {
                suppliers = await _supplierService.SearchAsync(search);
            }
            else
            {
                suppliers = await _supplierService.GetAllAsync();
            }

            // Apply sorting
            suppliers = sort switch
            {
                "name_desc" => suppliers.OrderByDescending(s => s.Name),
                "rating" => suppliers.OrderByDescending(s => s.Rating),
                "rating_desc" => suppliers.OrderByDescending(s => s.Rating),
                "delay" => suppliers.OrderByDescending(s => s.DelayCount),
                "active" => suppliers.OrderBy(s => !s.IsActive),
                _ => suppliers.OrderBy(s => s.Name)
            };

            ViewBag.SearchTerm = search;
            ViewBag.CurrentSort = sort;

            return View(suppliers);
        }

        // GET: Admin/Suppliers/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var supplier = await _supplierService.GetByIdAsync(id.Value);
            if (supplier == null)
            {
                return NotFound();
            }

            // Get products supplied by this supplier
            var products = await _supplierProductService.GetSupplierProductsAsync(id.Value);
            ViewBag.Products = products;
            ViewBag.TotalProducts = products.Count();
            ViewBag.AveragePurchasePrice = products.Any() ? products.Average(p => p.PurchasePrice) : 0;

            return View(supplier);
        }

        // GET: Admin/Suppliers/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Suppliers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Supplier supplier)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _supplierService.CreateAsync(supplier);
                    TempData["Success"] = "Supplier created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(supplier);
        }

        // GET: Admin/Suppliers/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var supplier = await _supplierService.GetByIdAsync(id.Value);
            if (supplier == null)
            {
                return NotFound();
            }
            return View(supplier);
        }

        // POST: Admin/Suppliers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Supplier supplier)
        {
            if (id != supplier.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _supplierService.UpdateAsync(supplier);
                    TempData["Success"] = "Supplier updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await SupplierExists(supplier.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(supplier);
        }

        // GET: Admin/Suppliers/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var supplier = await _supplierService.GetByIdAsync(id.Value);
            if (supplier == null)
            {
                return NotFound();
            }

            // Check if supplier has products
            var products = await _supplierProductService.GetSupplierProductsAsync(id.Value);
            ViewBag.HasProducts = products.Any();
            ViewBag.ProductsCount = products.Count();

            return View(supplier);
        }

        // POST: Admin/Suppliers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _supplierService.DeleteAsync(id);
                TempData["Success"] = "Supplier deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Suppliers/ToggleStatus
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                await _supplierService.ToggleStatusAsync(id);
                var supplier = await _supplierService.GetByIdAsync(id);
                return Json(new { success = true, isActive = supplier?.IsActive });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // GET: Admin/Suppliers/Products/5
        public async Task<IActionResult> Products(int id)
        {
            var supplier = await _supplierService.GetByIdAsync(id);
            if (supplier == null)
            {
                return NotFound();
            }

            var products = await _supplierProductService.GetSupplierProductsAsync(id);
            ViewBag.SupplierName = supplier.Name;
            ViewBag.SupplierId = supplier.Id;

            return View(products);
        }

        // GET: Admin/Suppliers/TopRated
        public async Task<IActionResult> TopRated(int count = 10)
        {
            var suppliers = await _supplierService.GetTopRatedSuppliersAsync(count);
            return View(suppliers);
        }

        // GET: Admin/Suppliers/Active
        public async Task<IActionResult> Active()
        {
            var suppliers = await _supplierService.GetActiveSuppliersAsync();
            return View("Index", suppliers);
        }

        // POST: Admin/Suppliers/UpdateRating
        [HttpPost]
        public async Task<IActionResult> UpdateRating(int id, decimal rating)
        {
            try
            {
                await _supplierService.UpdateSupplierRatingAsync(id, rating);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // POST: Admin/Suppliers/IncrementDelay
        [HttpPost]
        public async Task<IActionResult> IncrementDelay(int id)
        {
            try
            {
                await _supplierService.IncrementDelayCountAsync(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        private async Task<bool> SupplierExists(int id)
        {
            return await _supplierService.GetByIdAsync(id) != null;
        }
    }
}