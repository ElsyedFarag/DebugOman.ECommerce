using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Brands;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class BrandsController : Controller
    {
        private readonly IBrandService _brandService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<BrandsController> _logger;
        private readonly IAuditLogService _auditLogService;

        public BrandsController(
            IBrandService brandService,
            IWebHostEnvironment webHostEnvironment,
            ILogger<BrandsController> logger,
            IAuditLogService auditLogService)
        {
            _brandService = brandService;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
            _auditLogService = auditLogService;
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

        // GET: Admin/Brands
        public async Task<IActionResult> Index(string searchTerm, string statusFilter, string featuredFilter)
        {
            try
            {
                var viewModel = await _brandService.GetAllAsync(searchTerm, statusFilter, featuredFilter);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.StatusFilter = statusFilter;
                ViewBag.FeaturedFilter = featuredFilter;

                // Log view action
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Brand",
                    null
                );

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading brands index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "View",
                    "Brand",
                    null,
                    $"Failed to load brands list: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "Index",
                    false,
                    ex.Message
                );
                TempData["Error"] = "An error occurred while loading brands list.";
                return View(new BrandsManagementViewModel());
            }
        }

        // GET: Admin/Brands/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var brand = await _brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "View",
                        "Brand",
                        id.ToString(),
                        $"Brand with ID {id} not found",
                        null,
                        null,
                        "Brands",
                        "Details",
                        false,
                        "Brand not found"
                    );
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return NotFound();
                }

                await _brandService.IncrementViewCountAsync(id);

                // Log view details
                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Brand",
                    id.ToString()
                );

                return View(brand);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing brand details for ID {BrandId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "View",
                    "Brand",
                    id.ToString(),
                    $"Failed to load brand details: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "Details",
                    false,
                    ex.Message
                );
                TempData["Error"] = "An error occurred while loading brand details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Admin/Brands/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create brand form");
                TempData["Error"] = "An error occurred while loading the create form.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Brands/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBrandViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                return View(model);
            }

            try
            {
                if (model.LogoFile != null)
                    model.Logo = await SaveImage(model.LogoFile, "logos");

                if (model.BannerFile != null)
                    model.Banner = await SaveImage(model.BannerFile, "banners");

                model.CreatedBy = GetCurrentUserName();

                var brandId = await _brandService.CreateAsync(model);

                // Log create action with full details
                var newBrand = await _brandService.GetByIdAsync(brandId);
                await _auditLogService.LogCreateAsync(
                    newBrand,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Brand",
                    brandId.ToString()
                );

                TempData["Success"] = $"Brand '{model.Name}' created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating brand");

                // Log error
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Create",
                    "Brand",
                    null,
                    $"Failed to create brand: {ex.Message}",
                    JsonSerializer.Serialize(model),
                    null,
                    "Brands",
                    "Create",
                    false,
                    ex.Message
                );

                TempData["Error"] = $"Failed to create brand: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // GET: Admin/Brands/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var brand = await _brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "View",
                        "Brand",
                        id.ToString(),
                        $"Attempted to edit non-existent brand with ID {id}",
                        null,
                        null,
                        "Brands",
                        "Edit",
                        false,
                        "Brand not found"
                    );
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return NotFound();
                }

                var model = new EditBrandViewModel
                {
                    Id = brand.Id,
                    Name = brand.Name,
                    Slug = brand.Slug,
                    ShortDescription = brand.ShortDescription,
                    Description = brand.Description,
                    DisplayOrder = brand.DisplayOrder,
                    IsActive = brand.IsActive,
                    IsFeatured = brand.IsFeatured,
                    MetaTitle = brand.MetaTitle,
                    MetaDescription = brand.MetaDescription,
                    MetaKeywords = brand.MetaKeywords,
                    CanonicalUrl = brand.CanonicalUrl,
                    Website = brand.Website,
                    Email = brand.Email,
                    Phone = brand.Phone,
                    Address = brand.Address,
                    Logo = brand.Logo,
                    BannerImage = brand.BannerImage,
                    CreatedAt = brand.CreatedAt,
                    CreatedBy = brand.CreatedBy,
                    ViewCount = brand.ViewCount
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for brand ID {BrandId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "View",
                    "Brand",
                    id.ToString(),
                    $"Failed to load edit form: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "Edit",
                    false,
                    ex.Message
                );
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Brands/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditBrandViewModel model)
        {
            if (id != model.Id)
            {
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Update",
                    "Brand",
                    id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({model.Id})",
                    null,
                    null,
                    "Brands",
                    "Edit",
                    false,
                    "ID mismatch"
                );
                TempData["Error"] = "ID mismatch occurred.";
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                return View(model);
            }

            try
            {
                // Get old brand data before update for audit
                var oldBrand = await _brandService.GetByIdAsync(id);
                if (oldBrand == null)
                {
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return NotFound();
                }

                // Handle logo
                if (model.LogoFile != null)
                {
                    if (!string.IsNullOrEmpty(oldBrand.Logo))
                        DeleteImageFile(oldBrand.Logo);
                    model.Logo = await SaveImage(model.LogoFile, "logos");
                }
                else if (string.IsNullOrEmpty(model.Logo) && !string.IsNullOrEmpty(oldBrand.Logo))
                {
                    DeleteImageFile(oldBrand.Logo);
                    model.Logo = null!;
                }
                else
                {
                    model.Logo = oldBrand.Logo;
                }

                // Handle banner
                if (model.BannerFile != null)
                {
                    if (!string.IsNullOrEmpty(oldBrand.BannerImage))
                        DeleteImageFile(oldBrand.BannerImage);
                    model.BannerImage = await SaveImage(model.BannerFile, "banners");
                }
                else if (string.IsNullOrEmpty(model.BannerImage) && !string.IsNullOrEmpty(oldBrand.BannerImage))
                {
                    DeleteImageFile(oldBrand.BannerImage);
                    model.BannerImage = null!;
                }
                else
                {
                    model.BannerImage = oldBrand.BannerImage;
                }

                model.CreatedAt = oldBrand.CreatedAt;
                model.CreatedBy = GetCurrentUserName();
                model.ViewCount = oldBrand.ViewCount;

                await _brandService.UpdateAsync(model);

                // Log update action with old and new values
                var newBrand = await _brandService.GetByIdAsync(id);
                await _auditLogService.LogUpdateAsync(
                    oldBrand,
                    newBrand,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Brand",
                    id.ToString()
                );

                TempData["Success"] = $"Brand '{model.Name}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating brand {BrandId}", id);

                // Log error
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Update",
                    "Brand",
                    id.ToString(),
                    $"Failed to update brand: {ex.Message}",
                    JsonSerializer.Serialize(model),
                    null,
                    "Brands",
                    "Edit",
                    false,
                    ex.Message
                );

                TempData["Error"] = $"Failed to update brand: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // GET: Admin/Brands/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var brand = await _brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "View",
                        "Brand",
                        id.ToString(),
                        $"Attempted to delete non-existent brand with ID {id}",
                        null,
                        null,
                        "Brands",
                        "Delete",
                        false,
                        "Brand not found"
                    );
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return NotFound();
                }

                return View(brand);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for brand ID {BrandId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "View",
                    "Brand",
                    id.ToString(),
                    $"Failed to load delete confirmation: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "Delete",
                    false,
                    ex.Message
                );
                TempData["Error"] = "An error occurred while loading delete confirmation.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Admin/Brands/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var brand = await _brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Delete",
                        "Brand",
                        id.ToString(),
                        $"Attempted to delete non-existent brand with ID {id}",
                        null,
                        null,
                        "Brands",
                        "DeleteConfirmed",
                        false,
                        "Brand not found"
                    );
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if brand has products
                if (brand.ProductsCount > 0)
                {
                    var errorMsg = $"Cannot delete brand '{brand.Name}' because it has {brand.ProductsCount} products.";
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Delete",
                        "Brand",
                        id.ToString(),
                        errorMsg,
                        null,
                        null,
                        "Brands",
                        "DeleteConfirmed",
                        false,
                        errorMsg
                    );
                    TempData["Error"] = errorMsg;
                    return RedirectToAction(nameof(Index));
                }

                // Log delete action before deletion
                await _auditLogService.LogDeleteAsync(
                    brand,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Brand",
                    id.ToString()
                );

                if (!string.IsNullOrEmpty(brand.Logo))
                    DeleteImageFile(brand.Logo);
                if (!string.IsNullOrEmpty(brand.BannerImage))
                    DeleteImageFile(brand.BannerImage);

                await _brandService.DeleteAsync(id);
                TempData["Success"] = $"Brand '{brand.Name}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting brand {BrandId}", id);

                // Log error
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Delete",
                    "Brand",
                    id.ToString(),
                    $"Failed to delete brand: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "DeleteConfirmed",
                    false,
                    ex.Message
                );

                TempData["Error"] = $"Failed to delete brand: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Brands/ToggleStatus
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var brand = await _brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(),
                        GetCurrentUserName(),
                        "Approve",
                        "Brand",
                        id.ToString(),
                        $"Attempted to toggle status for non-existent brand with ID {id}",
                        null,
                        null,
                        "Brands",
                        "ToggleStatus",
                        false,
                        "Brand not found"
                    );
                    return Json(new { success = false, message = "Brand not found" });
                }

                var oldStatus = brand.IsActive;
                await _brandService.ToggleStatusAsync(id);

                // Log status change
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Approve",
                    "Brand",
                    id.ToString(),
                    $"Brand status toggled from {(oldStatus ? "Active" : "Inactive")} to {(oldStatus ? "Inactive" : "Active")}",
                    null,
                    null,
                    "Brands",
                    "ToggleStatus",
                    true,
                    null
                );

                return Json(new { success = true, message = $"Brand status updated successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling brand status {BrandId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Approve",
                    "Brand",
                    id.ToString(),
                    $"Failed to toggle status: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "ToggleStatus",
                    false,
                    ex.Message
                );
                return Json(new { success = false, message = $"Error toggling status: {ex.Message}" });
            }
        }

        // POST: Admin/Brands/UpdateOrder
        [HttpPost]
        public async Task<IActionResult> UpdateOrder([FromBody] List<BrandOrderUpdate> orders)
        {
            try
            {
                if (orders == null || orders.Count == 0)
                {
                    return Json(new { success = false, message = "No orders provided." });
                }

                foreach (var order in orders)
                {
                    await _brandService.UpdateDisplayOrderAsync(order.Id, order.DisplayOrder);
                }

                // Log order update
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Update",
                    "Brand",
                    null,
                    $"Updated display order for {orders.Count} brands",
                    null,
                    JsonSerializer.Serialize(orders),
                    "Brands",
                    "UpdateOrder",
                    true,
                    null
                );

                return Json(new { success = true, message = $"Display order updated for {orders.Count} brands successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating brand orders");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Update",
                    "Brand",
                    null,
                    $"Failed to update display orders: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "UpdateOrder",
                    false,
                    ex.Message
                );
                return Json(new { success = false, message = $"Error updating orders: {ex.Message}" });
            }
        }

        // POST: Admin/Brands/UploadBanner
        [HttpPost]
        public async Task<IActionResult> UploadBanner(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return Json(new { success = false, message = "No file uploaded" });

                var url = await SaveImage(file, "banners");

                // Log banner upload
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Import",
                    "Brand",
                    null,
                    $"Uploaded banner image: {file.FileName}",
                    null,
                    url,
                    "Brands",
                    "UploadBanner",
                    true,
                    null
                );

                return Json(new { success = true, url, message = "Banner uploaded successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading banner");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Import",
                    "Brand",
                    null,
                    $"Failed to upload banner: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "UploadBanner",
                    false,
                    ex.Message
                );
                return Json(new { success = false, message = $"Error uploading banner: {ex.Message}" });
            }
        }

        // POST: Admin/Brands/DeleteLogo
        [HttpPost]
        public async Task<IActionResult> DeleteLogo(string logoUrl)
        {
            try
            {
                if (string.IsNullOrEmpty(logoUrl))
                    return Json(new { success = false, message = "No logo URL provided." });

                DeleteImageFile(logoUrl);

                // Log logo deletion
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Delete",
                    "Brand",
                    null,
                    $"Deleted logo image: {logoUrl}",
                    logoUrl,
                    null,
                    "Brands",
                    "DeleteLogo",
                    true,
                    null
                );

                return Json(new { success = true, message = "Logo deleted successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting logo");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Delete",
                    "Brand",
                    null,
                    $"Failed to delete logo: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "DeleteLogo",
                    false,
                    ex.Message
                );
                return Json(new { success = false, message = $"Error deleting logo: {ex.Message}" });
            }
        }

        // POST: Admin/Brands/DeleteBanner
        [HttpPost]
        public async Task<IActionResult> DeleteBanner(string bannerUrl)
        {
            try
            {
                if (string.IsNullOrEmpty(bannerUrl))
                    return Json(new { success = false, message = "No banner URL provided." });

                DeleteImageFile(bannerUrl);

                // Log banner deletion
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Delete",
                    "Brand",
                    null,
                    $"Deleted banner image: {bannerUrl}",
                    bannerUrl,
                    null,
                    "Brands",
                    "DeleteBanner",
                    true,
                    null
                );

                return Json(new { success = true, message = "Banner deleted successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting banner");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Delete",
                    "Brand",
                    null,
                    $"Failed to delete banner: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "DeleteBanner",
                    false,
                    ex.Message
                );
                return Json(new { success = false, message = $"Error deleting banner: {ex.Message}" });
            }
        }

        // POST: Admin/Brands/Export
        [HttpPost]
        public async Task<IActionResult> Export(string format = "CSV")
        {
            try
            {
                // Log export action
                await _auditLogService.LogExportAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Brand",
                    format
                );

                var brands = await _brandService.GetAllAsync();

                if (format.ToUpper() == "CSV")
                {
                    var csv = await ExportToCsv(brands.Brands);
                    TempData["Success"] = "Brands exported successfully!";
                    return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"brands_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
                }

                return Json(new { success = false, message = "Unsupported format. Please use CSV." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting brands");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Export",
                    "Brand",
                    null,
                    $"Failed to export brands: {ex.Message}",
                    null,
                    null,
                    "Brands",
                    "Export",
                    false,
                    ex.Message
                );
                return Json(new { success = false, message = $"Error exporting brands: {ex.Message}" });
            }
        }

        // =========================
        // PRIVATE HELPERS
        // =========================
        private async Task<string> SaveImage(IFormFile imageFile, string subFolder)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null!;

            // Validate size (2MB for logos, 5MB for banners)
            int maxSize = subFolder == "logos" ? 2 : 5;
            if (imageFile.Length > maxSize * 1024 * 1024)
                throw new Exception($"File size cannot exceed {maxSize}MB");

            // Validate extension
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (subFolder == "logos")
                allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg" };

            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                throw new Exception($"Invalid file type. Allowed: {string.Join(", ", allowedExtensions)}");

            var fileName = $"{Guid.NewGuid()}_{DateTime.Now.Ticks}{extension}";
            var folderPath = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "brands", subFolder);
            var fullPath = Path.Combine(folderPath, fileName);

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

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

        private async Task<string> ExportToCsv(IEnumerable<BrandListItemViewModel> brands)
        {
            var csv = new StringBuilder();
            csv.AppendLine("ID,Name,Slug,IsActive,IsFeatured,Products Count,Display Order,Created At");

            foreach (var brand in brands)
            {
                csv.AppendLine($"\"{brand.Id}\",\"{brand.Name}\",\"{brand.Slug}\",\"{brand.IsActive}\",\"{brand.IsFeatured}\",\"{brand.ProductsCount}\",\"{brand.DisplayOrder}\",\"{brand.CreatedAt:yyyy-MM-dd HH:mm:ss}\"");
            }

            return csv.ToString();
        }
    }

    public class BrandOrderUpdate
    {
        public int Id { get; set; }
        public int DisplayOrder { get; set; }
    }
}