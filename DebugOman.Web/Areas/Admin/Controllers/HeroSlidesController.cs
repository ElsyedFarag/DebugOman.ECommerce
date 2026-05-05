using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.HeroSlides;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class HeroSlidesController : Controller
    {
        private readonly IHeroSlideService _heroSlideService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<HeroSlidesController> _logger;
        private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };
        private const long _maxImageSize = 5 * 1024 * 1024; // 5 MB

        public HeroSlidesController(
            IHeroSlideService heroSlideService,
            IAuditLogService auditLogService,
            ILogger<HeroSlidesController> logger)
        {
            _heroSlideService = heroSlideService;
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

        private HeroSlideViewModel MapToViewModel(HeroSlide entity)
        {
            return new HeroSlideViewModel
            {
                Id = entity.Id,
                Title = entity.Title,
                Subtitle = entity.Subtitle,
                Description = entity.Description,
                ImageUrl = entity.ImageUrl,
                CtaText = entity.CtaText,
                CtaLink = entity.CtaLink,
                Gradient = entity.Gradient,
                IsActive = entity.IsActive,
                Order = entity.Order
            };
        }

        private HeroSlide MapToEntity(HeroSlideViewModel viewModel)
        {
            return new HeroSlide
            {
                Id = viewModel.Id,
                Title = viewModel.Title,
                Subtitle = viewModel.Subtitle,
                Description = viewModel.Description,
                ImageUrl = viewModel.ImageUrl,
                CtaText = viewModel.CtaText,
                CtaLink = viewModel.CtaLink,
                Gradient = viewModel.Gradient,
                IsActive = viewModel.IsActive,
                Order = viewModel.Order
            };
        }

        #region Views

        public async Task<IActionResult> Index()
        {
            try
            {
                var slides = await _heroSlideService.GetAllAsync();
                var viewModels = slides.Select(MapToViewModel).ToList();

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "HeroSlide",
                    null
                );

                return View(viewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading hero slides index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "HeroSlide", null,
                    $"Failed to load slides list: {ex.Message}", null, null,
                    "HeroSlides", "Index", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading slides list.";
                return View(new List<HeroSlideViewModel>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var slide = await _heroSlideService.GetByIdAsync(id);
                var viewModel = MapToViewModel(slide);

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "HeroSlide",
                    id.ToString()
                );

                return View(viewModel);
            }
            catch (KeyNotFoundException)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "HeroSlide", id.ToString(),
                    $"HeroSlide with ID {id} not found", null, null,
                    "HeroSlides", "Details", false, "Not found"
                );
                TempData["Error"] = $"Slide with ID {id} not found.";
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing hero slide details for ID {SlideId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "HeroSlide", id.ToString(),
                    $"Failed to load slide details: {ex.Message}", null, null,
                    "HeroSlides", "Details", false, ex.Message
                );
                TempData["Error"] = "An error occurred while loading slide details.";
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion

        #region Create

        [HttpGet]
        public IActionResult Create()
        {
            return View(new HeroSlideViewModel
            {
                IsActive = true,
                Order = 0
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HeroSlideViewModel viewModel)
        {
            // التحقق من وجود صورة (إما URL أو ملف)
            if (string.IsNullOrEmpty(viewModel.ImageUrl) && viewModel.ImageFile == null)
            {
                ModelState.AddModelError("", "Please either upload an image or provide an image URL.");
            }

            // التحقق من صحة الصورة إذا تم رفعها
            if (viewModel.ImageFile != null)
            {
                if (!IsValidImageFile(viewModel.ImageFile))
                {
                    var extension = Path.GetExtension(viewModel.ImageFile.FileName)?.ToLowerInvariant();
                    if (!_allowedImageExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("ImageFile", $"Invalid file type. Allowed types: {string.Join(", ", _allowedImageExtensions)}");
                    }
                    if (viewModel.ImageFile.Length > _maxImageSize)
                    {
                        ModelState.AddModelError("ImageFile", $"File size cannot exceed {_maxImageSize / 1024 / 1024} MB");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var slide = MapToEntity(viewModel);
                    var newSlide = await _heroSlideService.CreateAsync(slide, viewModel.ImageFile);

                    await _auditLogService.LogCreateAsync(
                        newSlide,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "HeroSlide",
                        newSlide.Id.ToString()
                    );

                    TempData["Success"] = $"Hero slide '{newSlide.Title}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating hero slide");
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Create", "HeroSlide", null,
                        $"Failed to create slide: {ex.Message}",
                        JsonSerializer.Serialize(new { viewModel.Title, viewModel.ImageUrl, FileName = viewModel.ImageFile?.FileName }), null,
                        "HeroSlides", "Create", false, ex.Message
                    );
                    ModelState.AddModelError("", "An error occurred while creating the slide.");
                }
            }

            return View(viewModel);
        }

        #endregion

        #region Edit

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var slide = await _heroSlideService.GetByIdAsync(id);
                var viewModel = MapToViewModel(slide);
                return View(viewModel);
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = $"Slide with ID {id} not found.";
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for slide {SlideId}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, HeroSlideViewModel viewModel)
        {
            if (id != viewModel.Id)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "HeroSlide", id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({viewModel.Id})", null, null,
                    "HeroSlides", "Edit", false, "ID mismatch"
                );
                return NotFound();
            }

            // التحقق من صحة الصورة إذا تم رفعها
            if (viewModel.ImageFile != null)
            {
                if (!IsValidImageFile(viewModel.ImageFile))
                {
                    var extension = Path.GetExtension(viewModel.ImageFile.FileName)?.ToLowerInvariant();
                    if (!_allowedImageExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("ImageFile", $"Invalid file type. Allowed types: {string.Join(", ", _allowedImageExtensions)}");
                    }
                    if (viewModel.ImageFile.Length > _maxImageSize)
                    {
                        ModelState.AddModelError("ImageFile", $"File size cannot exceed {_maxImageSize / 1024 / 1024} MB");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var oldSlide = await _heroSlideService.GetByIdAsync(id);
                    var slide = MapToEntity(viewModel);

                    await _heroSlideService.UpdateAsync(slide, viewModel.ImageFile);

                    var newSlide = await _heroSlideService.GetByIdAsync(id);

                    await _auditLogService.LogUpdateAsync(
                        oldSlide,
                        newSlide,
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "HeroSlide",
                        id.ToString()
                    );

                    TempData["Success"] = $"Hero slide '{slide.Title}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (KeyNotFoundException)
                {
                    TempData["Error"] = $"Slide with ID {id} not found.";
                    return NotFound();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating hero slide {SlideId}", id);
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Update", "HeroSlide", id.ToString(),
                        $"Failed to update slide: {ex.Message}",
                        JsonSerializer.Serialize(new { viewModel.Title, viewModel.ImageUrl, FileName = viewModel.ImageFile?.FileName }), null,
                        "HeroSlides", "Edit", false, ex.Message
                    );
                    ModelState.AddModelError("", "An error occurred while updating the slide.");
                }
            }

            return View(viewModel);
        }

        #endregion

        #region Delete

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var slide = await _heroSlideService.GetByIdAsync(id);
                var viewModel = MapToViewModel(slide);
                return View(viewModel);
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = $"Slide with ID {id} not found.";
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for slide {SlideId}", id);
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
                var slide = await _heroSlideService.GetByIdAsync(id);

                if (slide == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "HeroSlide", id.ToString(),
                        $"Attempted to delete non-existent slide with ID {id}", null, null,
                        "HeroSlides", "DeleteConfirmed", false, "Slide not found"
                    );
                    TempData["Error"] = $"Slide with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _auditLogService.LogDeleteAsync(
                    slide,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "HeroSlide",
                    id.ToString()
                );

                await _heroSlideService.DeleteAsync(id);

                TempData["Success"] = $"Hero slide '{slide.Title}' deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = $"Slide with ID {id} not found.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting hero slide {SlideId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "HeroSlide", id.ToString(),
                    $"Failed to delete slide: {ex.Message}", null, null,
                    "HeroSlides", "DeleteConfirmed", false, ex.Message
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
                var slide = await _heroSlideService.GetByIdAsync(id);
                string oldStatus = slide.IsActive ? "Active" : "Inactive";

                await _heroSlideService.ToggleActiveAsync(id);

                var updatedSlide = await _heroSlideService.GetByIdAsync(id);
                string newStatus = updatedSlide.IsActive ? "Active" : "Inactive";

                await _auditLogService.LogUpdateAsync(
                    new { IsActive = oldStatus },
                    new { IsActive = newStatus },
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "HeroSlide",
                    id.ToString()
                );

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "ToggleActive", "HeroSlide", id.ToString(),
                    $"Slide status changed from {oldStatus} to {newStatus}", null, null,
                    "HeroSlides", "ToggleActive", true, null
                );

                TempData["Success"] = $"Hero slide '{slide.Title}' is now {(updatedSlide.IsActive ? "active" : "inactive")}.";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = $"Slide with ID {id} not found.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling active status for slide {SlideId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "ToggleActive", "HeroSlide", id.ToString(),
                    $"Failed to toggle status: {ex.Message}", null, null,
                    "HeroSlides", "ToggleActive", false, ex.Message
                );
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        #endregion
    }
}