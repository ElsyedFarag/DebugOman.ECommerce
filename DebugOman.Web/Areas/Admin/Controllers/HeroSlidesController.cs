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
    public class HeroSlidesController(
        IHeroSlideService heroSlideService,
        ILogger<HeroSlidesController> logger) : Controller
    {
        private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };
        private const long _maxImageSize = 5 * 1024 * 1024; // 5 MB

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
                var slides = await heroSlideService.GetAllAsync();
                var viewModels = slides.Select(MapToViewModel).ToList();

                return View(viewModels);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading hero slides index");
                TempData["Error"] = "An error occurred while loading slides list.";
                return View(new List<HeroSlideViewModel>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var slide = await heroSlideService.GetByIdAsync(id);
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
                logger.LogError(ex, "Error viewing hero slide details for ID {SlideId}", id);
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
            if (string.IsNullOrEmpty(viewModel.ImageUrl) && viewModel.ImageFile == null)
            {
                ModelState.AddModelError("", "Please either upload an image or provide an image URL.");
            }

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
                    var newSlide = await heroSlideService.CreateAsync(slide, viewModel.ImageFile);

                    TempData["Success"] = $"Hero slide '{newSlide.Title}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error creating hero slide");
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
                var slide = await heroSlideService.GetByIdAsync(id);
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
                logger.LogError(ex, "Error loading edit form for slide {SlideId}", id);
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
                    var oldSlide = await heroSlideService.GetByIdAsync(id);
                    var slide = MapToEntity(viewModel);

                    await heroSlideService.UpdateAsync(slide, viewModel.ImageFile);

                    var newSlide = await heroSlideService.GetByIdAsync(id);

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
                    logger.LogError(ex, "Error updating hero slide {SlideId}", id);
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
                var slide = await heroSlideService.GetByIdAsync(id);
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
                logger.LogError(ex, "Error loading delete confirmation for slide {SlideId}", id);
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
                var slide = await heroSlideService.GetByIdAsync(id);

                if (slide == null)
                {
                    TempData["Error"] = $"Slide with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                await heroSlideService.DeleteAsync(id);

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
                logger.LogError(ex, "Error deleting hero slide {SlideId}", id);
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
                var slide = await heroSlideService.GetByIdAsync(id);
                string oldStatus = slide.IsActive ? "Active" : "Inactive";

                await heroSlideService.ToggleActiveAsync(id);

                var updatedSlide = await heroSlideService.GetByIdAsync(id);
                string newStatus = updatedSlide.IsActive ? "Active" : "Inactive";


                TempData["Success"] = $"Hero slide '{slide.Title}' is now {(updatedSlide.IsActive ? "active" : "inactive")}.";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = $"Slide with ID {id} not found.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error toggling active status for slide {SlideId}", id);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        #endregion
    }
}