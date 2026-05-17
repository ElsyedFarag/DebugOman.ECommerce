using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using DebugOman.Application.Interfaces;
using DebugOman.Application.Helpers.Constants;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using DebugOman.Application.ViewModels.Categories;
using System.Text.Json;
using DebugOman.Domain.Entities;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CategoriesController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly INotificationService _notificationService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(
            ICategoryService categoryService,
            INotificationService notificationService,
            UserManager<ApplicationUser> userManager,
            IAuditLogService auditLogService,
            ILogger<CategoriesController> logger)
        {
            _categoryService = categoryService;
            _notificationService = notificationService;
            _userManager = userManager;
            _auditLogService = auditLogService;
            _logger = logger;
        }

        // ================================
        // Helpers
        // ================================
        private string GetUserId() => _userManager.GetUserId(User) ?? "Anonymous";
        private string GetUserName() => User.Identity?.Name ?? "Anonymous";

        private async Task LoadParentCategoriesAsync()
        {
            var categories = await _categoryService.GetCategoriesSelectList();
            ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name");
        }

        // ================================
        // Index
        // ================================
        public async Task<IActionResult> Index()
        {
            try
            {
                var categories = await _categoryService.GetAllAsync();

                await _auditLogService.LogViewAsync(
                    GetUserId(),
                    GetUserName(),
                    "Category"
                );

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
                _logger.LogError(ex, "Error loading categories index");

                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "View",
                    "Category",
                    null,
                    $"Failed to load categories list: {ex.Message}",
                    null,
                    null,
                    "Categories",
                    "Index",
                    false,
                    ex.Message
                );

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
                var category = await _categoryService.GetByIdAsync(id);

                if (category == null)
                {
                    await _auditLogService.LogAsync(
                        GetUserId(),
                        GetUserName(),
                        "View",
                        "Category",
                        id.ToString(),
                        $"Category with ID {id} not found",
                        null,
                        null,
                        "Categories",
                        "Details",
                        false,
                        "Category not found"
                    );
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return NotFound();
                }

                await _auditLogService.LogViewAsync(
                    GetUserId(),
                    GetUserName(),
                    "Category",
                    id.ToString()
                );

                return View(category);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing category details for ID {CategoryId}", id);
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "View",
                    "Category",
                    id.ToString(),
                    $"Failed to load category details: {ex.Message}",
                    null,
                    null,
                    "Categories",
                    "Details",
                    false,
                    ex.Message
                );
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
                _logger.LogError(ex, "Error loading create category form");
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
                var createdCategory = await _categoryService.CreateAsync(model, GetUserId(), GetUserName());

                // Log create action in controller
                await _auditLogService.LogCreateAsync(
                    createdCategory,
                    GetUserId(),
                    GetUserName(),
                    "Category",
                    createdCategory.Id.ToString()
                );

                TempData["Success"] = $"Category '{model.Name}' created successfully!";

                var admins = await _userManager.GetUsersInRoleAsync(RoleConst.Admin);
                var adminIds = admins.Select(u => u.Id).ToList();

                await _notificationService.SendBulkNotificationAsync(
                    adminIds,
                    "New Category Created",
                    $"Category '{model.Name}' was created by {GetUserName()}",
                    NotificationType.Info,
                    "/Admin/Categories"
                );

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");

                // Log error
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "Create",
                    "Category",
                    null,
                    $"Failed to create category '{model.Name}': {ex.Message}",
                    JsonSerializer.Serialize(model),
                    null,
                    "Categories",
                    "Create",
                    false,
                    ex.Message
                );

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
                var category = await _categoryService.GetByIdAsync(id);

                if (category == null)
                {
                    await _auditLogService.LogAsync(
                        GetUserId(),
                        GetUserName(),
                        "View",
                        "Category",
                        id.ToString(),
                        $"Attempted to edit non-existent category with ID {id}",
                        null,
                        null,
                        "Categories",
                        "Edit",
                        false,
                        "Category not found"
                    );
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
                _logger.LogError(ex, "Error loading edit form for category ID {CategoryId}", id);
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "View",
                    "Category",
                    id.ToString(),
                    $"Failed to load edit form: {ex.Message}",
                    null,
                    null,
                    "Categories",
                    "Edit",
                    false,
                    ex.Message
                );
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
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "Update",
                    "Category",
                    id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({model.Id})",
                    null,
                    null,
                    "Categories",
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
                await LoadParentCategoriesAsync();
                return View(model);
            }

            try
            {
                // Get old category before update for audit
                var oldCategory = await _categoryService.GetByIdAsync(id);
                if (oldCategory == null)
                {
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return NotFound();
                }

                await _categoryService.UpdateAsync(model, GetUserId(), GetUserName());

                // Log update action in controller
                var updatedCategory = await _categoryService.GetByIdAsync(id);
                await _auditLogService.LogUpdateAsync(
                    oldCategory,
                    updatedCategory,
                    GetUserId(),
                    GetUserName(),
                    "Category",
                    id.ToString()
                );

                TempData["Success"] = $"Category '{model.Name}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category ID {CategoryId}", id);

                // Log error
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "Update",
                    "Category",
                    id.ToString(),
                    $"Failed to update category: {ex.Message}",
                    JsonSerializer.Serialize(model),
                    null,
                    "Categories",
                    "Edit",
                    false,
                    ex.Message
                );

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
                var category = await _categoryService.GetByIdAsync(id);

                if (category == null)
                {
                    await _auditLogService.LogAsync(
                        GetUserId(),
                        GetUserName(),
                        "View",
                        "Category",
                        id.ToString(),
                        $"Attempted to delete non-existent category with ID {id}",
                        null,
                        null,
                        "Categories",
                        "Delete",
                        false,
                        "Category not found"
                    );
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
                _logger.LogError(ex, "Error loading delete confirmation for category ID {CategoryId}", id);
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "View",
                    "Category",
                    id.ToString(),
                    $"Failed to load delete confirmation: {ex.Message}",
                    null,
                    null,
                    "Categories",
                    "Delete",
                    false,
                    ex.Message
                );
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
                var categoryToDelete = await _categoryService.GetByIdAsync(id);
                if (categoryToDelete == null)
                {
                    await _auditLogService.LogAsync(
                        GetUserId(),
                        GetUserName(),
                        "Delete",
                        "Category",
                        id.ToString(),
                        $"Attempted to delete non-existent category with ID {id}",
                        null,
                        null,
                        "Categories",
                        "DeleteConfirmed",
                        false,
                        "Category not found"
                    );
                    TempData["Error"] = $"Category with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if category has subcategories or products
                if (categoryToDelete.SubCategoriesCount > 0)
                {
                    var errorMsg = $"Cannot delete category '{categoryToDelete.Name}' because it has {categoryToDelete.SubCategoriesCount} sub-category(s).";
                    await _auditLogService.LogAsync(
                        GetUserId(),
                        GetUserName(),
                        "Delete",
                        "Category",
                        id.ToString(),
                        errorMsg,
                        null,
                        null,
                        "Categories",
                        "DeleteConfirmed",
                        false,
                        errorMsg
                    );
                    TempData["Error"] = errorMsg;
                    return RedirectToAction(nameof(Index));
                }

                if (categoryToDelete.ProductsCount > 0)
                {
                    var errorMsg = $"Cannot delete category '{categoryToDelete.Name}' because it has {categoryToDelete.ProductsCount} product(s).";
                    await _auditLogService.LogAsync(
                        GetUserId(),
                        GetUserName(),
                        "Delete",
                        "Category",
                        id.ToString(),
                        errorMsg,
                        null,
                        null,
                        "Categories",
                        "DeleteConfirmed",
                        false,
                        errorMsg
                    );
                    TempData["Error"] = errorMsg;
                    return RedirectToAction(nameof(Index));
                }

                await _categoryService.DeleteAsync(id, GetUserId(), GetUserName());

                // Log delete action in controller
                await _auditLogService.LogDeleteAsync(
                    categoryToDelete,
                    GetUserId(),
                    GetUserName(),
                    "Category",
                    id.ToString()
                );

                TempData["Success"] = $"Category '{categoryToDelete.Name}' deleted successfully!";

                // Send notification to admins
                var admins = await _userManager.GetUsersInRoleAsync(RoleConst.Admin);
                var adminIds = admins.Select(u => u.Id).ToList();

                await _notificationService.SendBulkNotificationAsync(
                    adminIds,
                    "Category Deleted",
                    $"Category '{categoryToDelete.Name}' was deleted by {GetUserName()}",
                    NotificationType.Warning,
                    "/Admin/Categories"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category ID {CategoryId}", id);

                // Log error
                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "Delete",
                    "Category",
                    id.ToString(),
                    $"Failed to delete category: {ex.Message}",
                    null,
                    null,
                    "Categories",
                    "DeleteConfirmed",
                    false,
                    ex.Message
                );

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
                // Log export action
                await _auditLogService.LogExportAsync(
                    GetUserId(),
                    GetUserName(),
                    "Category",
                    format
                );

                var categories = await _categoryService.GetAllAsync();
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
                _logger.LogError(ex, "Error exporting categories");

                await _auditLogService.LogAsync(
                    GetUserId(),
                    GetUserName(),
                    "Export",
                    "Category",
                    null,
                    $"Failed to export categories: {ex.Message}",
                    null,
                    null,
                    "Categories",
                    "Export",
                    false,
                    ex.Message
                );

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