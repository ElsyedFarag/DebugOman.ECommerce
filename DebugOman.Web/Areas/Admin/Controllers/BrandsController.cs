using Microsoft.AspNetCore.Mvc;
using DebugOman.Domain.Entities;
using DebugOman.Application.Interfaces;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class BrandsController : Controller
    {
        private readonly IBrandService _brandService;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public BrandsController(IBrandService brandService, IWebHostEnvironment webHostEnvironment)
        {
            _brandService = brandService;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Admin/Brands
        public async Task<IActionResult> Index()
        {
            var brands = await _brandService.GetAllAsync();
            return View(brands);
        }

        // GET: Admin/Brands/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var brand = await _brandService.GetByIdAsync(id);
            if (brand == null)
                return NotFound();

            return View(brand);
        }

        // GET: Admin/Brands/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Brands/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Brand brand, IFormFile? logoFile)
        {
            if (!ModelState.IsValid)
                return View(brand);

            try
            {
                // Handle logo upload
                if (logoFile != null)
                {
                    brand.Logo = await SaveImage(logoFile);
                }

                await _brandService.CreateAsync(brand);
                TempData["Success"] = "Brand created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(brand);
            }
        }

        // POST: Admin/Brands/UploadLogo (AJAX)
        [HttpPost]
        public async Task<IActionResult> UploadLogo(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return Json(new { success = false, message = "No file uploaded" });

                var fileName = await SaveImage(file);
                return Json(new { success = true, url = fileName });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/Brands/DeleteLogo
        [HttpPost]
        public IActionResult DeleteLogo(string logoUrl)
        {
            try
            {
                if (!string.IsNullOrEmpty(logoUrl))
                {
                    var filePath = Path.Combine(_webHostEnvironment.WebRootPath, logoUrl.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception)
            {
                return Json(new { success = false });
            }
        }

        // GET: Admin/Brands/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var brand = await _brandService.GetByIdAsync(id);
            if (brand == null)
                return NotFound();

            return View(brand);
        }

        // POST: Admin/Brands/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Brand brand, IFormFile? logoFile)
        {
            if (id != brand.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(brand);

            try
            {
                // Handle logo upload
                if (logoFile != null)
                {
                    // Delete old logo if exists
                    if (!string.IsNullOrEmpty(brand.Logo))
                    {
                        var oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath, brand.Logo.TrimStart('/'));
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    brand.Logo = await SaveImage(logoFile);
                }

                await _brandService.UpdateAsync(brand);
                TempData["Success"] = "Brand updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(brand);
            }
        }

        // GET: Admin/Brands/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var brand = await _brandService.GetByIdAsync(id);
            if (brand == null)
                return NotFound();

            return View(brand);
        }

        // POST: Admin/Brands/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var brand = await _brandService.GetByIdAsync(id);
                if (brand != null && !string.IsNullOrEmpty(brand.Logo))
                {
                    // Delete logo file
                    var filePath = Path.Combine(_webHostEnvironment.WebRootPath, brand.Logo.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                await _brandService.DeleteAsync(id);
                TempData["Success"] = "Brand deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<string> SaveImage(IFormFile file)
        {
            // Create unique filename
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);

            // Create directory if not exists
            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "brands");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // Save file
            var filePath = Path.Combine(uploadsFolder, fileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Return relative path
            return $"/uploads/brands/{fileName}";
        }
    }
}