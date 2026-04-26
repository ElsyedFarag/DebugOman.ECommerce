using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Services;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CategoriesController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly INotificationService _notificationService;
        private readonly UserManager<IdentityUser> _userManager;
        public CategoriesController(ICategoryService categoryService, INotificationService notificationService, UserManager<IdentityUser> userManager)
        {
            _categoryService = categoryService;
            _notificationService = notificationService;
            _userManager = userManager;
        }

        // GET: Admin/Categories
        public async Task<IActionResult> Index()
        {
            var categories = await _categoryService.GetAllAsync();
            return View(categories);
        }

        // GET: Admin/Categories/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);

            if (category == null)
                return NotFound();

            return View(category);
        }

        // GET: Admin/Categories/Create
        public async Task<IActionResult> Create()
        {
            var categories = await _categoryService.GetAllAsync();

            ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name");

            return View();
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (!ModelState.IsValid)
            {
                await LoadParentCategoriesAsync();
                return View(category);
            }

            try
            {
                await _categoryService.CreateAsync(category);

                // لو محتاج ترسل إشعار (اختياري) بعد إنشاء التصنيف
                var adminUsers = await _userManager.GetUsersInRoleAsync(RoleConst.Admin);
                var adminIds = adminUsers.Select(u => u.Id).ToList();

                await _notificationService.SendBulkNotificationAsync(
                    userIds: adminIds,
                    title: "New Category Created",
                    message: $"Category '{category.Name}' was created by {User.Identity?.Name}",
                    type: NotificationType.Info,
                    link: "/Admin/Categories"
                );

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadParentCategoriesAsync();
                return View(category);
            }
        }

        // GET: Admin/Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);

            if (category == null)
                return NotFound();

            var categories = await _categoryService.GetAllAsync();
            ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name", category.ParentCategoryId);

            return View(category);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (id != category.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                var categories = await _categoryService.GetAllAsync();
                ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name", category.ParentCategoryId);

                return View(category);
            }

            try
            {
                await _categoryService.UpdateAsync(category);
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);

                var categories = await _categoryService.GetAllAsync();
                ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name", category.ParentCategoryId);

                return View(category);
            }
        }

        // GET: Admin/Categories/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);

            if (category == null)
                return NotFound();

            return View(category);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _categoryService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadParentCategoriesAsync()
        {
            var categories = await _categoryService.GetAllAsync();
            ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name");
        }
    }
}