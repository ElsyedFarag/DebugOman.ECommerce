using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class BannersController(
        IBannerService bannerService,
        ILogger<BannersController> logger) : Controller
    {
        private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };
        private const long _maxImageSize = 5 * 1024 * 1024; // 5 MB


        private bool IsValidImageFile(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return _allowedImageExtensions.Contains(extension) && file.Length <= _maxImageSize;
        }

        #region Views

        public async Task<IActionResult> Index()
        {
            try
            {
                var banners = await bannerService.GetActiveAsync();

                // Get all banners for stats (including inactive)
                var allBanners = await bannerService.GetAllAsync();

                ViewBag.TotalBanners = allBanners.Count();
                ViewBag.ActiveBanners = allBanners.Count(b => b.IsActive);
                ViewBag.InactiveBanners = allBanners.Count(b => !b.IsActive);

                

                return View(banners);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading banners index");
                TempData["Error"] = "An error occurred while loading banners list.";
                return View(new List<Banner>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var banner = await bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return NotFound();
                }

                return View(banner);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error viewing banner details for ID {BannerId}", id);
                TempData["Error"] = "An error occurred while loading banner details.";
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion

        #region Create

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Banner
            {
                IsActive = true,
                Order = 0
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Banner banner, IFormFile? imageFile)
        {
            // التحقق من وجود صورة
            if (string.IsNullOrEmpty(banner.ImageUrl) && imageFile == null)
            {
                ModelState.AddModelError("", "Please either upload an image or provide an image URL.");
            }

            // التحقق من صحة الصورة إذا تم رفعها
            if (imageFile != null)
            {
                if (!IsValidImageFile(imageFile))
                {
                    var extension = Path.GetExtension(imageFile.FileName)?.ToLowerInvariant();
                    if (!_allowedImageExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("imageFile", $"Invalid file type. Allowed types: {string.Join(", ", _allowedImageExtensions)}");
                    }
                    if (imageFile.Length > _maxImageSize)
                    {
                        ModelState.AddModelError("imageFile", $"File size cannot exceed {_maxImageSize / 1024 / 1024} MB");
                    }
                }
                else
                {
                    // حفظ الصورة
                    banner.ImageUrl = await SaveImageAsync(imageFile);
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await bannerService.AddAsync(banner);

                    
                    TempData["Success"] = $"Banner '{banner.Title}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error creating banner");
                    ModelState.AddModelError("", "An error occurred while creating the banner.");
                }
            }

            return View(banner);
        }

        #endregion

        #region Edit

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var banner = await bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return NotFound();
                }

                return View(banner);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading edit form for banner {BannerId}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Banner banner, IFormFile? imageFile)
        {
            if (id != banner.Id)
            {
                return NotFound();
            }

            // التحقق من صحة الصورة إذا تم رفعها
            if (imageFile != null)
            {
                if (!IsValidImageFile(imageFile))
                {
                    var extension = Path.GetExtension(imageFile.FileName)?.ToLowerInvariant();
                    if (!_allowedImageExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("imageFile", $"Invalid file type. Allowed types: {string.Join(", ", _allowedImageExtensions)}");
                    }
                    if (imageFile.Length > _maxImageSize)
                    {
                        ModelState.AddModelError("imageFile", $"File size cannot exceed {_maxImageSize / 1024 / 1024} MB");
                    }
                }
                else
                {
                    // حذف الصورة القديمة إذا كانت موجودة
                    var oldBanner = await bannerService.GetByIdAsync(id);
                    if (oldBanner != null && !string.IsNullOrEmpty(oldBanner.ImageUrl) && !oldBanner.ImageUrl.StartsWith("http"))
                    {
                        DeleteOldImage(oldBanner.ImageUrl);
                    }
                    // حفظ الصورة الجديدة
                    banner.ImageUrl = await SaveImageAsync(imageFile);
                }
            }
            else
            {
                // الاحتفاظ بالصورة القديمة
                var oldBanner = await bannerService.GetByIdAsync(id);
                if (oldBanner != null)
                {
                    banner.ImageUrl = oldBanner.ImageUrl;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var oldBanner = await bannerService.GetByIdAsync(id);

                    await bannerService.UpdateAsync(banner);


                    TempData["Success"] = $"Banner '{banner.Title}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error updating banner {BannerId}", id);
                    ModelState.AddModelError("", "An error occurred while updating the banner.");
                }
            }

            return View(banner);
        }

        #endregion

        #region Delete

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var banner = await bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return NotFound();
                }

                return View(banner);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading delete confirmation for banner {BannerId}", id);
                TempData["Error"] = "An error occurred.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var banner = await bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (!string.IsNullOrEmpty(banner.ImageUrl) && !banner.ImageUrl.StartsWith("http"))
                {
                    DeleteOldImage(banner.ImageUrl);
                }


                await bannerService.DeleteAsync(id);

                TempData["Success"] = $"Banner '{banner.Title}' deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting banner {BannerId}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        #endregion

        #region Toggle Active Status

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            try
            {
                var banner = await bannerService.GetByIdAsync(id);
                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                string oldStatus = banner.IsActive ? "Active" : "Inactive";
                banner.IsActive = !banner.IsActive;
                await bannerService.UpdateAsync(banner);
                string newStatus = banner.IsActive ? "Active" : "Inactive";


                TempData["Success"] = $"Banner '{banner.Title}' is now {(banner.IsActive ? "active" : "inactive")}.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error toggling active status for banner {BannerId}", id);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region Private Helper Methods

        private async Task<string> SaveImageAsync(IFormFile imageFile)
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "banners");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var fileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(imageFile.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return $"/uploads/banners/{fileName}";
        }

        private void DeleteOldImage(string imageUrl)
        {
            try
            {
                var relativePath = imageUrl.TrimStart('/');
                var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error deleting old image: {ImageUrl}", imageUrl);
            }
        }

        #endregion
    }
}