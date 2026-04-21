using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SystemSettingsController : Controller
    {
        private readonly ISystemSettingService _settingService;

        public SystemSettingsController(ISystemSettingService settingService)
        {
            _settingService = settingService;
        }

        // ========================
        // Index - Settings by group
        // ========================
        public async Task<IActionResult> Index(string? group = null)
        {
            var groups = await _settingService.GetAllGroupsAsync();

            if (string.IsNullOrEmpty(group))
                group = groups.FirstOrDefault()?.Name;

            var settings = await _settingService.GetSettingsByGroupAsync(group);
            ViewBag.Groups = groups;
            ViewBag.CurrentGroup = group;

            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string group, Dictionary<string, string> settings)
        {
            try
            {
                await _settingService.UpdateSettingsAsync(settings);
                TempData["Success"] = "Settings saved successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { group });
        }

        // ========================
        // Create Setting
        // ========================
        public async Task<IActionResult> Create()
        {
            ViewBag.Groups = await _settingService.GetAllGroupsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SystemSetting setting)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _settingService.CreateAsync(setting);
                    TempData["Success"] = "Setting created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            ViewBag.Groups = await _settingService.GetAllGroupsAsync();
            return View(setting);
        }

        // ========================
        // Edit Setting
        // ========================
        public async Task<IActionResult> Edit(int id)
        {
            var setting = await _settingService.GetByIdAsync(id);
            if (setting == null || setting.Id == 0)
                return NotFound();

            ViewBag.Groups = await _settingService.GetAllGroupsAsync();
            return View(setting);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SystemSetting setting)
        {
            if (id != setting.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _settingService.UpdateAsync(setting);
                    TempData["Success"] = "Setting updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            ViewBag.Groups = await _settingService.GetAllGroupsAsync();
            return View(setting);
        }

        // ========================
        // Delete Setting
        // ========================
        public async Task<IActionResult> Delete(int id)
        {
            var setting = await _settingService.GetByIdAsync(id);
            if (setting == null || setting.Id == 0)
                return NotFound();

            return View(setting);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _settingService.DeleteAsync(id);
                TempData["Success"] = "Setting deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Groups Management
        // ========================
        public async Task<IActionResult> Groups()
        {
            var groups = await _settingService.GetAllGroupsAsync();
            return View(groups);
        }

        [HttpGet]
        public IActionResult CreateGroup()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateGroup(SystemSettingGroup group)
        {
            if (ModelState.IsValid)
            {
                await _settingService.CreateGroupAsync(group);
                TempData["Success"] = "Group created successfully!";
                return RedirectToAction(nameof(Groups));
            }
            return View(group);
        }

        [HttpGet]
        public async Task<IActionResult> EditGroup(int id)
        {
            var groups = await _settingService.GetAllGroupsAsync();
            var group = groups.FirstOrDefault(g => g.Id == id);
            if (group == null)
                return NotFound();

            return View(group);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditGroup(int id, SystemSettingGroup group)
        {
            if (id != group.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                await _settingService.UpdateGroupAsync(group);
                TempData["Success"] = "Group updated successfully!";
                return RedirectToAction(nameof(Groups));
            }
            return View(group);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGroup(int id)
        {
            try
            {
                await _settingService.DeleteGroupAsync(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Export/Import
        // ========================
        [HttpPost]
        public async Task<IActionResult> Export()
        {
            var data = await _settingService.ExportSettingsAsync();
            return File(data, "application/json", $"settings_{DateTime.Now:yyyyMMdd}.json");
        }

        [HttpPost]
        public async Task<IActionResult> Import(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to import";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                await _settingService.ImportSettingsAsync(ms.ToArray());
                TempData["Success"] = "Settings imported successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Reset to Default
        // ========================
        [HttpPost]
        public async Task<IActionResult> ResetToDefault()
        {
            try
            {
                await _settingService.InitializeDefaultSettingsAsync();
                TempData["Success"] = "Settings reset to default successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}