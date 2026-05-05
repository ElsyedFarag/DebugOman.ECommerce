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
    public class BannersController : Controller
    {
        private readonly IBannerService _bannerService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<BannersController> _logger;
        private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };
        private const long _maxImageSize = 5 * 1024 * 1024; // 5 MB

        public BannersController(
            IBannerService bannerService,
            IAuditLogService auditLogService,
            ILogger<BannersController> logger)
        {
            _bannerService = bannerService;
            _auditLogService = auditLogService;
            _logger = logger;
        }

        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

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
                var banners = await _bannerService.GetActiveAsync();

                // Get all banners for stats (including inactive)
                var allBanners = await _bannerService.GetAllAsync();

                ViewBag.TotalBanners = allBanners.Count();
                ViewBag.ActiveBanners = allBanners.Count(b => b.IsActive);
                ViewBag.InactiveBanners = allBanners.Count(b => !b.IsActive);

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Banner",
                    null
                );

                return View(banners);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading banners index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Banner", null,
                    $"Failed to load banners list: {ex.Message}", null, null,
                    "Banners", "Index", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading banners list.";
                return View(new List<Banner>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var banner = await _bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Banner", id.ToString(),
                        $"Banner with ID {id} not found", null, null,
                        "Banners", "Details", false, "Not found"
                    );
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return NotFound();
                }

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Banner",
                    id.ToString()
                );

                return View(banner);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing banner details for ID {BannerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Banner", id.ToString(),
                    $"Failed to load banner details: {ex.Message}", null, null,
                    "Banners", "Details", false, ex.Message
                );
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
                    await _bannerService.AddAsync(banner);

                    await _auditLogService.LogCreateAsync(
                        banner,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Banner",
                        banner.Id.ToString()
                    );

                    TempData["Success"] = $"Banner '{banner.Title}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating banner");
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Create", "Banner", null,
                        $"Failed to create banner: {ex.Message}",
                        JsonSerializer.Serialize(new { banner.Title, banner.ImageUrl, FileName = imageFile?.FileName }), null,
                        "Banners", "Create", false, ex.Message
                    );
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
                var banner = await _bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return NotFound();
                }

                return View(banner);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for banner {BannerId}", id);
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
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Banner", id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({banner.Id})", null, null,
                    "Banners", "Edit", false, "ID mismatch"
                );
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
                    var oldBanner = await _bannerService.GetByIdAsync(id);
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
                var oldBanner = await _bannerService.GetByIdAsync(id);
                if (oldBanner != null)
                {
                    banner.ImageUrl = oldBanner.ImageUrl;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var oldBanner = await _bannerService.GetByIdAsync(id);

                    await _bannerService.UpdateAsync(banner);

                    await _auditLogService.LogUpdateAsync(
                        oldBanner,
                        banner,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Banner",
                        id.ToString()
                    );

                    TempData["Success"] = $"Banner '{banner.Title}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating banner {BannerId}", id);
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Update", "Banner", id.ToString(),
                        $"Failed to update banner: {ex.Message}",
                        JsonSerializer.Serialize(new { banner.Title, banner.ImageUrl, FileName = imageFile?.FileName }), null,
                        "Banners", "Edit", false, ex.Message
                    );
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
                var banner = await _bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return NotFound();
                }

                return View(banner);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for banner {BannerId}", id);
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
                var banner = await _bannerService.GetByIdAsync(id);

                if (banner == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "Banner", id.ToString(),
                        $"Attempted to delete non-existent banner with ID {id}", null, null,
                        "Banners", "DeleteConfirmed", false, "Banner not found"
                    );
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // حذف الصورة من السيرفر
                if (!string.IsNullOrEmpty(banner.ImageUrl) && !banner.ImageUrl.StartsWith("http"))
                {
                    DeleteOldImage(banner.ImageUrl);
                }

                await _auditLogService.LogDeleteAsync(
                    banner,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Banner",
                    id.ToString()
                );

                await _bannerService.DeleteAsync(id);

                TempData["Success"] = $"Banner '{banner.Title}' deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting banner {BannerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "Banner", id.ToString(),
                    $"Failed to delete banner: {ex.Message}", null, null,
                    "Banners", "DeleteConfirmed", false, ex.Message
                );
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
                var banner = await _bannerService.GetByIdAsync(id);
                if (banner == null)
                {
                    TempData["Error"] = $"Banner with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                string oldStatus = banner.IsActive ? "Active" : "Inactive";
                banner.IsActive = !banner.IsActive;
                await _bannerService.UpdateAsync(banner);
                string newStatus = banner.IsActive ? "Active" : "Inactive";

                await _auditLogService.LogUpdateAsync(
                    new { IsActive = oldStatus },
                    new { IsActive = newStatus },
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Banner",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "ToggleActive", "Banner", id.ToString(),
                    $"Banner status changed from {oldStatus} to {newStatus}", null, null,
                    "Banners", "ToggleActive", true, null
                );

                TempData["Success"] = $"Banner '{banner.Title}' is now {(banner.IsActive ? "active" : "inactive")}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling active status for banner {BannerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "ToggleActive", "Banner", id.ToString(),
                    $"Failed to toggle status: {ex.Message}", null, null,
                    "Banners", "ToggleActive", false, ex.Message
                );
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
                _logger.LogWarning(ex, "Error deleting old image: {ImageUrl}", imageUrl);
            }
        }

        #endregion
    }
}