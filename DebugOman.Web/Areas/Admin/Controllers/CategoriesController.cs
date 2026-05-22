using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using DebugOman.Application.Interfaces;
using DebugOman.Application.Helpers.Constants;
using Microsoft.AspNetCore.Identity;
using DebugOman.Application.ViewModels.Categories;
using DebugOman.Domain.Entities;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CategoriesController(
        ICategoryService categoryService,
        UserManager<ApplicationUser> userManager,
        ILogger<CategoriesController> logger) : Controller
    {

        // ================================
        // Helpers
        // ================================
        private string GetUserId() => userManager.GetUserId(User) ?? "Anonymous";
        private string GetUserName() => User.Identity?.Name ?? "Anonymous";

        private async Task LoadParentCategoriesAsync()
        {
            var categories = await categoryService.GetCategoriesSelectList();
            ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name");
        }

        // ================================
        // Index
        // ================================
        public async Task<IActionResult> Index()
        {
            try
            {
                var categories = await categoryService.GetAllAsync();

                var data = categories.Select(c => new CategoryDisplayViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Color = c.Color,
                    Icon = c.Icon,
                    ParentCategoryId = c.ParentCategoryId,
                    ParentCategoryName = c.ParentCategory?.Name,
                    SubCategoriesCount = c.SubCategories?.Count() ?? 0,
                    ProductsCount = c.Products?.Count() ?? 0
                }).ToList();

                var vm = new CategoriesManagementViewModel
                {
                    Categories = data,
                    Statistics = new CategoriesStatisticsViewModel
                    {
                        TotalCategories = data.Count,
                        ParentCategoriesCount = data.Count(x => x.ParentCategoryId == null),
                        SubCategoriesCount = data.Sum(x => x.SubCategoriesCount)
                    }
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading categories index");

                TempData["Error"] = "An error occurred while loading categories list.";

                return View(new CategoriesManagementViewModel
                {
                    Categories = new List<CategoryDisplayViewModel>(),
                    Statistics = new CategoriesStatisticsViewModel()
                });
            }
        }

        // ================================
        // Details
        // ================================
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var category = await categoryService.GetByIdAsync(id);

                if (category == null)
                {
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return NotFound();
                }

                
                return View(category);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error viewing category details for ID {CategoryId}", id);
                TempData["Error"] = "An error occurred while loading category details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // ================================
        // Create
        // ================================
        public async Task<IActionResult> Create()
        {
            try
            {
                await LoadParentCategoriesAsync();
                return View();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading create category form");
                TempData["Error"] = "An error occurred while loading the create form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateCategoryViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                await LoadParentCategoriesAsync();
                return View(model);
            }

            try
            {
                var createdCategory = await categoryService.CreateAsync(model, GetUserId(), GetUserName());


                TempData["Success"] = $"Category '{model.Name}' created successfully!";

                var admins = await userManager.GetUsersInRoleAsync(RoleConst.Admin);
                var adminIds = admins.Select(u => u.Id).ToList();

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating category");


                TempData["Error"] = $"Failed to create category: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                await LoadParentCategoriesAsync();
                return View(model);
            }
        }

        // ================================
        // Edit
        // ================================
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var category = await categoryService.GetByIdAsync(id);

                if (category == null)
                {
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return NotFound();
                }

                await LoadParentCategoriesAsync();

                var vm = new EditCategoryViewModel
                {
                    Id = category.Id,
                    Color = category.Color,
                    Icon = category.Icon,
                    Name = category.Name,
                    Description = category.Description,
                    Slug = category.Slug,
                    ParentCategoryId = category.ParentCategoryId,
                    ProductsCount = category.ProductsCount,
                    SubCategoriesCount = category.SubCategoriesCount
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading edit form for category ID {CategoryId}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditCategoryViewModel model)
        {
            if (id != model.Id)
            {
                TempData["Error"] = "ID mismatch occurred.";
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                await LoadParentCategoriesAsync();
                return View(model);
            }

            try
            {

                await categoryService.UpdateAsync(model, GetUserId(), GetUserName());

                TempData["Success"] = $"Category '{model.Name}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating category ID {CategoryId}", id);

                TempData["Error"] = $"Failed to update category: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                await LoadParentCategoriesAsync();
                return View(model);
            }
        }

        // ================================
        // Delete
        // ================================
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var category = await categoryService.GetByIdAsync(id);

                if (category == null)
                {
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return NotFound();
                }

                // Check if category has subcategories or products
                if (category.SubCategoriesCount > 0)
                {
                    TempData["Error"] = $"Cannot delete category '{category.Name}' because it has {category.SubCategoriesCount} sub-category(s). Please delete or move sub-categories first.";
                    return RedirectToAction(nameof(Index));
                }

                if (category.ProductsCount > 0)
                {
                    TempData["Error"] = $"Cannot delete category '{category.Name}' because it has {category.ProductsCount} product(s). Please delete or move products first.";
                    return RedirectToAction(nameof(Index));
                }

                return View(category);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading delete confirmation for category ID {CategoryId}", id);
                TempData["Error"] = "An error occurred while loading delete confirmation.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                // Get category before deletion for audit
                var categoryToDelete = await categoryService.GetByIdAsync(id);
                if (categoryToDelete == null)
                {
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if category has subcategories or products
                if (categoryToDelete.SubCategoriesCount > 0)
                {
                    var errorMsg = $"Cannot delete category '{categoryToDelete.Name}' because it has {categoryToDelete.SubCategoriesCount} sub-category(s).";
                    TempData["Error"] = errorMsg;
                    return RedirectToAction(nameof(Index));
                }

                if (categoryToDelete.ProductsCount > 0)
                {
                    var errorMsg = $"Cannot delete category '{categoryToDelete.Name}' because it has {categoryToDelete.ProductsCount} product(s).";
                   
                    TempData["Error"] = errorMsg;
                    return RedirectToAction(nameof(Index));
                }

                await categoryService.DeleteAsync(id, GetUserId(), GetUserName());


                TempData["Success"] = $"Category '{categoryToDelete.Name}' deleted successfully!";

            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting category ID {CategoryId}", id);


                TempData["Error"] = $"Failed to delete category: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ================================
        // Export (Optional)
        // ================================
        [HttpPost]
        public async Task<IActionResult> Export(string format = "CSV")
        {
            try
            {
               

                var categories = await categoryService.GetAllAsync();
                var data = categories.Select(c => new CategoryDisplayViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    ParentCategoryId = c.ParentCategoryId,
                    ParentCategoryName = c.ParentCategory?.Name,
                    SubCategoriesCount = c.SubCategories?.Count() ?? 0,
                    ProductsCount = c.Products?.Count() ?? 0
                }).ToList();
                if (format.ToUpper() == "CSV")
                {
                    var csv = await ExportCategoriesToCsv(data);
                    TempData["Success"] = "Categories exported successfully!";
                    return File(
                        System.Text.Encoding.UTF8.GetBytes(csv),
                        "text/csv",
                        $"categories_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                    );
                }

                return Json(new { success = false, message = "Unsupported format. Please use CSV." });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting categories");

                TempData["Error"] = $"Failed to export categories: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<string> ExportCategoriesToCsv(IEnumerable<CategoryDisplayViewModel> categories)
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("ID,Name,Slug,Parent Category,Sub Categories Count,Products Count");

            foreach (var category in categories)
            {
                var parentName = category.ParentCategoryName ?? "None";
                csv.AppendLine($"\"{category.Id}\",\"{category.Name}\",\"{category.Slug}\",\"{parentName}\",\"{category.SubCategoriesCount}\",\"{category.ProductsCount}\"");
            }

            return csv.ToString();
        }
    }
}