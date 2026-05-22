using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UsersController(IUserService userService,
        RoleManager<IdentityRole> roleManager,
        IRoleService roleService) : Controller
    {

        // ========================
        // Index - List all users
        // ========================
        public async Task<IActionResult> Index(string search = "", string role = "", int page = 1)
        {
            int pageSize = 10;
            IEnumerable<ApplicationUser> users;

            if (!string.IsNullOrWhiteSpace(search))
            {
                users = await userService.SearchUsersAsync(search);
            }
            else if (!string.IsNullOrWhiteSpace(role))
            {
                users = await userService.GetUsersInRoleAsync(role);
            }
            else
            {
                users = await userService.GetAllUsersAsync();
            }

            var totalCount = users.Count();
            var pagedUsers = users.Skip((page - 1) * pageSize).Take(pageSize);
            var roles = await roleService.GetAllRolesAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.SearchTerm = search;
            ViewBag.RoleFilter = role;
            ViewBag.Roles = new SelectList(roles, "Name", "Name", role);
            ViewBag.TotalCount = totalCount;
            ViewBag.Statistics = await userService.GetUsersByRoleStatisticsAsync();

            return View(pagedUsers);
        }

        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var user = await userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var userRoles = await userService.GetUserRolesAsync(id);
            var allRoles =await roleService.GetAllRolesAsync();
            var userClaims = await userService.GetUserClaimsAsync(id);

            ViewBag.UserRoles = userRoles;
            ViewBag.AllRoles = new SelectList(allRoles, "Name", "Name");
            ViewBag.UserClaims = userClaims;
            ViewBag.IsLockedOut = await userService.IsUserLockedOutAsync(id);
            ViewBag.IsEmailConfirmed = await userService.IsEmailConfirmedAsync(id);

            return View(user);
        }

        // ========================
        // Create
        // ========================
        public async Task<IActionResult> Create()
        {
            var roles =await roleService.GetAllRolesAsync();
            ViewBag.Roles = new SelectList(roles, "Name", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ApplicationUser user, string password, string role)
        {
            if (ModelState.IsValid)
            {
                user.UserName = user.Email;
                var result = await userService.CreateUserAsync(user, password, role);

                if (result.Succeeded)
                {
                    TempData["Success"] = "User created successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            var roles =await roleService.GetAllRolesAsync();
            ViewBag.Roles = new SelectList(roles, "Name", "Name", role);
            return View(user);
        }

        // ========================
        // Edit
        // ========================
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var user = await userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var roles =await roleService.GetAllRolesAsync();
            var userRoles = await userService.GetUserRolesAsync(id);

            ViewBag.Roles = new SelectList(roles, "Name", "Name");
            ViewBag.UserRoles = userRoles;

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, ApplicationUser user, List<string> roles)
        {
            if (id != user.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                // Update user basic info
                user.UserName = user.Email;
                var result = await userService.UpdateUserAsync(user);

                if (result.Succeeded)
                {
                    // Update roles
                    var currentRoles = await userService.GetUserRolesAsync(id);
                    var rolesToAdd = roles.Except(currentRoles).ToList();
                    var rolesToRemove = currentRoles.Except(roles).ToList();

                    if (rolesToAdd.Any())
                        await userService.AddUserToRolesAsync(id, rolesToAdd);

                    if (rolesToRemove.Any())
                        await userService.RemoveUserFromRolesAsync(id, rolesToRemove);

                    TempData["Success"] = "User updated successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            var allRoles =await roleService.GetAllRolesAsync();
            ViewBag.Roles = new SelectList(allRoles, "Name", "Name");
            ViewBag.UserRoles = roles;

            return View(user);
        }

        // ========================
        // Delete
        // ========================
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var user = await userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var userRoles = await userService.GetUserRolesAsync(id);
            ViewBag.UserRoles = string.Join(", ", userRoles);

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var result = await userService.DeleteUserAsync(id);

            if (result.Succeeded)
                TempData["Success"] = "User deleted successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Lock/Unlock User
        // ========================
        [HttpPost]
        public async Task<IActionResult> LockUser(string id, int days = 30)
        {
            var result = await userService.LockUserAsync(id, days);

            if (result.Succeeded)
                TempData["Success"] = $"User locked for {days} days!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UnlockUser(string id)
        {
            var result = await userService.UnlockUserAsync(id);

            if (result.Succeeded)
                TempData["Success"] = "User unlocked successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Confirm Email
        // ========================
        [HttpPost]
        public async Task<IActionResult> ConfirmEmail(string id)
        {
            var result = await userService.ConfirmEmailAsync(id);

            if (result.Succeeded)
                TempData["Success"] = "Email confirmed successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Details), new { id });
        }

        // ========================
        // Reset Password
        // ========================
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var user = await userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            ViewBag.UserEmail = user.Email;
            ViewBag.UserId = id;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Passwords do not match");
                ViewBag.UserId = id;
                return View();
            }

            var result = await userService.ResetPasswordAsync(id, newPassword);

            if (result.Succeeded)
            {
                TempData["Success"] = "Password reset successfully!";
                return RedirectToAction(nameof(Details), new { id });
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            ViewBag.UserId = id;
            return View();
        }

        // ========================
        // Bulk Operations
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(string[] userIds)
        {
            if (userIds == null || !userIds.Any())
            {
                TempData["Error"] = "No users selected";
                return RedirectToAction(nameof(Index));
            }

            var result = await userService.BulkDeleteUsersAsync(userIds);

            if (result.Succeeded)
                TempData["Success"] = $"{userIds.Length} users deleted successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkLock(string[] userIds, int days = 30)
        {
            if (userIds == null || !userIds.Any())
            {
                TempData["Error"] = "No users selected";
                return RedirectToAction(nameof(Index));
            }

            var result = await userService.BulkLockUsersAsync(userIds, days);

            if (result.Succeeded)
                TempData["Success"] = $"{userIds.Length} users locked for {days} days!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUnlock(string[] userIds)
        {
            if (userIds == null || !userIds.Any())
            {
                TempData["Error"] = "No users selected";
                return RedirectToAction(nameof(Index));
            }

            var result = await userService.BulkUnlockUsersAsync(userIds);

            if (result.Succeeded)
                TempData["Success"] = $"{userIds.Length} users unlocked successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Export
        // ========================
        [HttpPost]
        public async Task<IActionResult> Export()
        {
            var data = await userService.ExportUsersToExcelAsync();
            return File(data, "text/csv", $"Users_{DateTime.Now:yyyyMMdd}.csv");
        }
    }
}