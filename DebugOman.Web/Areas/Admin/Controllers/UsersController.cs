using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UsersController : Controller
    {
        private readonly IUserService _userService;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsersController(IUserService userService, RoleManager<IdentityRole> roleManager)
        {
            _userService = userService;
            _roleManager = roleManager;
        }

        // ========================
        // Index - List all users
        // ========================
        public async Task<IActionResult> Index(string search = "", string role = "", int page = 1)
        {
            int pageSize = 10;
            IEnumerable<IdentityUser> users;

            if (!string.IsNullOrWhiteSpace(search))
            {
                users = await _userService.SearchUsersAsync(search);
            }
            else if (!string.IsNullOrWhiteSpace(role))
            {
                users = await _userService.GetUsersInRoleAsync(role);
            }
            else
            {
                users = await _userService.GetAllUsersAsync();
            }

            var totalCount = users.Count();
            var pagedUsers = users.Skip((page - 1) * pageSize).Take(pageSize);
            var roles = await _userService.GetAllRolesAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.SearchTerm = search;
            ViewBag.RoleFilter = role;
            ViewBag.Roles = new SelectList(roles, "Name", "Name", role);
            ViewBag.TotalCount = totalCount;
            ViewBag.Statistics = await _userService.GetUsersByRoleStatisticsAsync();

            return View(pagedUsers);
        }

        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var user = await _userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var userRoles = await _userService.GetUserRolesAsync(id);
            var allRoles = await _userService.GetAllRolesAsync();
            var userClaims = await _userService.GetUserClaimsAsync(id);

            ViewBag.UserRoles = userRoles;
            ViewBag.AllRoles = new SelectList(allRoles, "Name", "Name");
            ViewBag.UserClaims = userClaims;
            ViewBag.IsLockedOut = await _userService.IsUserLockedOutAsync(id);
            ViewBag.IsEmailConfirmed = await _userService.IsEmailConfirmedAsync(id);

            return View(user);
        }

        // ========================
        // Create
        // ========================
        public async Task<IActionResult> Create()
        {
            var roles = await _userService.GetAllRolesAsync();
            ViewBag.Roles = new SelectList(roles, "Name", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(IdentityUser user, string password, string role)
        {
            if (ModelState.IsValid)
            {
                user.UserName = user.Email;
                var result = await _userService.CreateUserAsync(user, password, role);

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

            var roles = await _userService.GetAllRolesAsync();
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

            var user = await _userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var roles = await _userService.GetAllRolesAsync();
            var userRoles = await _userService.GetUserRolesAsync(id);

            ViewBag.Roles = new SelectList(roles, "Name", "Name");
            ViewBag.UserRoles = userRoles;

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, IdentityUser user, List<string> roles)
        {
            if (id != user.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                // Update user basic info
                user.UserName = user.Email;
                var result = await _userService.UpdateUserAsync(user);

                if (result.Succeeded)
                {
                    // Update roles
                    var currentRoles = await _userService.GetUserRolesAsync(id);
                    var rolesToAdd = roles.Except(currentRoles).ToList();
                    var rolesToRemove = currentRoles.Except(roles).ToList();

                    if (rolesToAdd.Any())
                        await _userService.AddUserToRolesAsync(id, rolesToAdd);

                    if (rolesToRemove.Any())
                        await _userService.RemoveUserFromRolesAsync(id, rolesToRemove);

                    TempData["Success"] = "User updated successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            var allRoles = await _userService.GetAllRolesAsync();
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

            var user = await _userService.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var userRoles = await _userService.GetUserRolesAsync(id);
            ViewBag.UserRoles = string.Join(", ", userRoles);

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var result = await _userService.DeleteUserAsync(id);

            if (result.Succeeded)
                TempData["Success"] = "User deleted successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Roles Management
        // ========================
        public async Task<IActionResult> Roles()
        {
            var roles = await _userService.GetAllRolesAsync();
            var statistics = await _userService.GetUsersByRoleStatisticsAsync();

            ViewBag.Statistics = statistics;
            return View(roles);
        }

        [HttpGet]
        public IActionResult CreateRole()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRole(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                ModelState.AddModelError("", "Role name is required");
                return View();
            }

            var result = await _userService.CreateRoleAsync(roleName);

            if (result.Succeeded)
                TempData["Success"] = $"Role '{roleName}' created successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Roles));
        }

        [HttpGet]
        public async Task<IActionResult> EditRole(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var roles = await _userService.GetAllRolesAsync();
            var role = roles.FirstOrDefault(r => r.Id == id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole(string id, string roleName)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrWhiteSpace(roleName))
            {
                TempData["Error"] = "Invalid role data";
                return RedirectToAction(nameof(Roles));
            }

            var result = await _userService.UpdateRoleAsync(id, roleName);

            if (result.Succeeded)
                TempData["Success"] = $"Role updated successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Roles));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRole(string id)
        {
            var result = await _userService.DeleteRoleAsync(id);

            if (result.Succeeded)
                TempData["Success"] = "Role deleted successfully!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Roles));
        }

        // ========================
        // Lock/Unlock User
        // ========================
        [HttpPost]
        public async Task<IActionResult> LockUser(string id, int days = 30)
        {
            var result = await _userService.LockUserAsync(id, days);

            if (result.Succeeded)
                TempData["Success"] = $"User locked for {days} days!";
            else
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UnlockUser(string id)
        {
            var result = await _userService.UnlockUserAsync(id);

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
            var result = await _userService.ConfirmEmailAsync(id);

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

            var user = await _userService.GetByIdAsync(id);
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

            var result = await _userService.ResetPasswordAsync(id, newPassword);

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

            var result = await _userService.BulkDeleteUsersAsync(userIds);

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

            var result = await _userService.BulkLockUsersAsync(userIds, days);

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

            var result = await _userService.BulkUnlockUsersAsync(userIds);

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
            var data = await _userService.ExportUsersToExcelAsync();
            return File(data, "text/csv", $"Users_{DateTime.Now:yyyyMMdd}.csv");
        }
    }
}