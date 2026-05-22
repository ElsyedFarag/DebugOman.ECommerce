using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Brands;
using System.Text;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    public class BrandsController(
        IBrandService brandService,
        IWebHostEnvironment webHostEnvironment,
        ILogger<BrandsController> logger
            ) : AdminControllerBase(logger)
    {

        // GET: Admin/Brands
        public async Task<IActionResult> Index(string searchTerm, string statusFilter, string featuredFilter)
        {
            try
            {
                var viewModel = await brandService.GetAllAsync(searchTerm, statusFilter, featuredFilter);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.StatusFilter = statusFilter;
                ViewBag.FeaturedFilter = featuredFilter;


                return View(viewModel);
            }
            catch (Exception ex)
            { 
                Logger.LogError(ex, "Error loading brands index");
                TempData["Error"] = "An error occurred while loading brands list.";
                return View(new BrandsManagementViewModel());
            }
        }

        // GET: Admin/Brands/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var brand = await brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return NotFound();
                }

                await brandService.IncrementViewCountAsync(id);


                return View(brand);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing brand details for ID {BrandId}", id);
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

                var brandId = await brandService.CreateAsync(model);

                // Log create action with full details
                var newBrand = await brandService.GetByIdAsync(brandId);

                TempData["Success"] = $"Brand '{model.Name}' created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating brand");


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
                var brand = await brandService.GetByIdAsync(id);
                if (brand == null)
                {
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
                var oldBrand = await brandService.GetByIdAsync(id);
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

                await brandService.UpdateAsync(model);

                // Log update action with old and new values
                var newBrand = await brandService.GetByIdAsync(id);
                TempData["Success"] = $"Brand '{model.Name}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating brand {BrandId}", id);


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
                var brand = await brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return NotFound();
                }

                return View(brand);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for brand ID {BrandId}", id);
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
                var brand = await brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    TempData["Error"] = $"Brand with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if brand has products
                if (brand.ProductsCount > 0)
                {
                    var errorMsg = $"Cannot delete brand '{brand.Name}' because it has {brand.ProductsCount} products.";
                   
                    TempData["Error"] = errorMsg;
                    return RedirectToAction(nameof(Index));
                }

                if (!string.IsNullOrEmpty(brand.Logo))
                    DeleteImageFile(brand.Logo);
                if (!string.IsNullOrEmpty(brand.BannerImage))
                    DeleteImageFile(brand.BannerImage);

                await brandService.DeleteAsync(id);
                TempData["Success"] = $"Brand '{brand.Name}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting brand {BrandId}", id);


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
                var brand = await brandService.GetByIdAsync(id);
                if (brand == null)
                {
                    return Json(new { success = false, message = "Brand not found" });
                }

                var oldStatus = brand.IsActive;
                await brandService.ToggleStatusAsync(id);


                return Json(new { success = true, message = $"Brand status updated successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling brand status {BrandId}", id);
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
                    await brandService.UpdateDisplayOrderAsync(order.Id, order.DisplayOrder);
                }

                return Json(new { success = true, message = $"Display order updated for {orders.Count} brands successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating brand orders");
               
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


                return Json(new { success = true, url, message = "Banner uploaded successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading banner");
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


                return Json(new { success = true, message = "Logo deleted successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting logo");
                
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


                return Json(new { success = true, message = "Banner deleted successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting banner");
                return Json(new { success = false, message = $"Error deleting banner: {ex.Message}" });
            }
        }

        // POST: Admin/Brands/Export
        [HttpPost]
        public async Task<IActionResult> Export(string format = "CSV")
        {
            try
            {

                var brands = await brandService.GetAllAsync();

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
            var folderPath = Path.Combine(webHostEnvironment.WebRootPath, "uploads", "brands", subFolder);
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

            var filePath = Path.Combine(webHostEnvironment.WebRootPath, imageUrl.TrimStart('/'));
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