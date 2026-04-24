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
        private readonly ILogger<BrandsController> _logger;

        public BrandsController(
            IBrandService brandService,
            IWebHostEnvironment webHostEnvironment,
            ILogger<BrandsController> logger)
        {
            _brandService = brandService;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }

        // GET: Admin/Brands
        public async Task<IActionResult> Index()
        {
            var brands = await _brandService.GetAllAsync();

            // Debug information
            var brandCount = brands.Count();
            System.Diagnostics.Debug.WriteLine($"=== BRANDS COUNT: {brandCount} ===");

            if (brandCount > 0)
            {
                var firstBrand = brands.First();
                System.Diagnostics.Debug.WriteLine($"First Brand: ID={firstBrand.Id}, Name={firstBrand.Name}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("No brands found in database!");
            }

            // Optional: Add to ViewBag for display
            ViewBag.BrandCount = brandCount;
            ViewBag.HasBrands = brandCount > 0;

            return View(brands);
        }

        // GET: Admin/Brands/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var brand = await _brandService.GetByIdAsync(id);
            if (brand == null)
                return NotFound();

            // Increment view count
            await _brandService.IncrementViewCountAsync(id);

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
        public async Task<IActionResult> Create(Brand brand, IFormFile? logoFile, IFormFile? bannerFile)
        {
            if (!ModelState.IsValid)
                return View(brand);

            try
            {
                // Handle logo upload
                if (logoFile != null)
                {
                    brand.Logo = await SaveImage(logoFile, "logos");
                }

                // Handle banner upload
                if (bannerFile != null)
                {
                    brand.BannerImage = await SaveImage(bannerFile, "banners");
                }

                // Set timestamps
                brand.CreatedAt = DateTime.UtcNow;
                brand.CreatedBy = User.Identity?.Name ?? "System";
                brand.ViewCount = 0;

                await _brandService.CreateAsync(brand);
                TempData["Success"] = "Brand created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating brand");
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

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    return Json(new { success = false, message = "Invalid file type. Allowed: JPG, PNG, WEBP, SVG" });
                }

                // Validate file size (max 2MB)
                if (file.Length > 2 * 1024 * 1024)
                {
                    return Json(new { success = false, message = "File size must be less than 2MB" });
                }

                var fileName = await SaveImage(file, "logos");
                return Json(new { success = true, url = fileName });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading logo");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/Brands/UploadBanner (AJAX)
        [HttpPost]
        public async Task<IActionResult> UploadBanner(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return Json(new { success = false, message = "No file uploaded" });

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    return Json(new { success = false, message = "Invalid file type. Allowed: JPG, PNG, WEBP" });
                }

                // Validate file size (max 5MB for banners)
                if (file.Length > 5 * 1024 * 1024)
                {
                    return Json(new { success = false, message = "File size must be less than 5MB" });
                }

                var fileName = await SaveImage(file, "banners");
                return Json(new { success = true, url = fileName });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading banner");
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
                    DeleteImageFile(logoUrl);
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting logo");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/Brands/DeleteBanner
        [HttpPost]
        public IActionResult DeleteBanner(string bannerUrl)
        {
            try
            {
                if (!string.IsNullOrEmpty(bannerUrl))
                {
                    DeleteImageFile(bannerUrl);
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting banner");
                return Json(new { success = false, message = ex.Message });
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
        public async Task<IActionResult> Edit(int id, Brand brand, IFormFile? logoFile, IFormFile? bannerFile)
        {
            if (id != brand.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(brand);

            try
            {
                var existingBrand = await _brandService.GetByIdAsync(id);
                if (existingBrand == null)
                    return NotFound();

                // Handle logo upload
                if (logoFile != null)
                {
                    // Delete old logo if exists
                    if (!string.IsNullOrEmpty(existingBrand.Logo))
                    {
                        DeleteImageFile(existingBrand.Logo);
                    }
                    brand.Logo = await SaveImage(logoFile, "logos");
                }
                else
                {
                    brand.Logo = existingBrand.Logo;
                }

                // Handle banner upload
                if (bannerFile != null)
                {
                    // Delete old banner if exists
                    if (!string.IsNullOrEmpty(existingBrand.BannerImage))
                    {
                        DeleteImageFile(existingBrand.BannerImage);
                    }
                    brand.BannerImage = await SaveImage(bannerFile, "banners");
                }
                else
                {
                    brand.BannerImage = existingBrand.BannerImage;
                }

                // Preserve metadata
                brand.CreatedAt = existingBrand.CreatedAt;
                brand.CreatedBy = existingBrand.CreatedBy;
                brand.ViewCount = existingBrand.ViewCount;
                brand.UpdatedAt = DateTime.UtcNow;
                brand.UpdatedBy = User.Identity?.Name ?? "System";

                await _brandService.UpdateAsync(brand);
                TempData["Success"] = "Brand updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating brand {BrandId}", id);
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
                if (brand != null)
                {
                    // Delete logo file if exists
                    if (!string.IsNullOrEmpty(brand.Logo))
                    {
                        DeleteImageFile(brand.Logo);
                    }

                    // Delete banner file if exists
                    if (!string.IsNullOrEmpty(brand.BannerImage))
                    {
                        DeleteImageFile(brand.BannerImage);
                    }
                }

                await _brandService.DeleteAsync(id);
                TempData["Success"] = "Brand deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting brand {BrandId}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Brands/ToggleStatus
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                await _brandService.ToggleStatusAsync(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/Brands/UpdateOrder
        [HttpPost]
        public async Task<IActionResult> UpdateOrder([FromBody] List<BrandOrderUpdate> orders)
        {
            try
            {
                foreach (var order in orders)
                {
                    await _brandService.UpdateDisplayOrderAsync(order.Id, order.DisplayOrder);
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Helper Methods
        private async Task<string> SaveImage(IFormFile file, string subFolder)
        {
            // Create unique filename
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);

            // Create directory if not exists
            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "brands", subFolder);
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // Optimize image before saving (optional)
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Return relative path
            return $"/uploads/brands/{subFolder}/{fileName}";
        }

        private void DeleteImageFile(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl)) return;

            var filePath = Path.Combine(_webHostEnvironment.WebRootPath, imageUrl.TrimStart('/'));
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
                _logger.LogInformation("Deleted image file: {FilePath}", filePath);
            }
        }
    }

    public class BrandOrderUpdate
    {
        public int Id { get; set; }
        public int DisplayOrder { get; set; }
    }
}