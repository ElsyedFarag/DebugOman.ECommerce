using System.Security.Claims;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class RolesController(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IRoleService roleService) : Controller
    {
        private async Task<(string userId, string userName)> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
            var userName = User.Identity?.Name ?? "System";
            return (userId, userName);
        }

        // ========================
        // Role Management
        // ========================

        public async Task<IActionResult> Index()
        {
            var (userId, userName) = await GetCurrentUserAsync();
            var roles = await roleService.GetAllRolesAsync();
            var usersPerRole = await roleService.GetUsersPerRoleAsync();

            ViewBag.UsersPerRole = usersPerRole;
            ViewBag.TotalRoles = roles.Count();
            ViewBag.TotalUsers = (await userManager.Users.ToListAsync()).Count;


            return View(roles);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string roleName, string? description)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (string.IsNullOrWhiteSpace(roleName))
            {
                ModelState.AddModelError("", "Role name is required");
                return View();
            }

            try
            {
                var result = await roleService.CreateRoleAsync(roleName, description);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{roleName}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            return View();
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var role = await roleService.GetRoleByIdAsync(id);
            if (role == null)
                return NotFound();

            return View(role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, string roleName, string? description)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (string.IsNullOrEmpty(id))
                return NotFound();

            try
            {
                var result = await roleService.UpdateRoleAsync(id, roleName, description);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{roleName}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            var role = await roleService.GetRoleByIdAsync(id);
            return View(role);
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var role = await roleService.GetRoleByIdAsync(id);
            if (role == null)
                return NotFound();

            var usersInRole = await roleService.GetUsersInRoleAsync(role.Name!);
            ViewBag.UsersCount = usersInRole.Count;

            return View(role);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            if (string.IsNullOrEmpty(id))
                return NotFound();

            try
            {
                var role = await roleService.GetRoleByIdAsync(id);
                var roleName = role?.Name;

                var result = await roleService.DeleteRoleAsync(id);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{roleName}' deleted successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // User Role Management
        // ========================

        public async Task<IActionResult> Users(string? roleId)
        {
            var users = await userManager.Users.ToListAsync();
            var roles = await roleService.GetAllRolesAsync();

            // Create a dictionary to store user roles
            var userRolesDictionary = new Dictionary<string, IList<string>>();
            foreach (var user in users)
            {
                var userRoles = await roleService.GetUserRolesAsync(user.Id);
                userRolesDictionary[user.Id] = userRoles;
            }

            ViewBag.Roles = new SelectList(roles, "Id", "Name", roleId);
            ViewBag.SelectedRoleId = roleId;
            ViewBag.UserRolesDictionary = userRolesDictionary;

            if (!string.IsNullOrEmpty(roleId))
            {
                var role = await roleService.GetRoleByIdAsync(roleId);
                if (role != null)
                {
                    var usersInRole = await roleService.GetUsersInRoleAsync(role.Name!);
                    ViewBag.UsersInRole = usersInRole.Select(u => u.Id).ToHashSet();
                }
            }

            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignRole(string userId, string roleId)
        {
            var (currentUserId, currentUserName) = await GetCurrentUserAsync();

            try
            {
                var role = await roleService.GetRoleByIdAsync(roleId);
                if (role == null)
                {
                    TempData["Error"] = "Role not found";
                    return RedirectToAction(nameof(Users));
                }

                var user = await userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction(nameof(Users));
                }

                var result = await roleService.AssignRoleToUserAsync(userId, role.Name!);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{role.Name}' assigned to user '{user.Email}' successfully!";
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        TempData["Error"] = error.Description;
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Users), new { roleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRole(string userId, string roleId)
        {
            var (currentUserId, currentUserName) = await GetCurrentUserAsync();

            try
            {
                var role = await roleService.GetRoleByIdAsync(roleId);
                if (role == null)
                {
                    TempData["Error"] = "Role not found";
                    return RedirectToAction(nameof(Users));
                }

                var user = await userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction(nameof(Users));
                }

                var result = await roleService.RemoveRoleFromUserAsync(userId, role.Name!);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{role.Name}' removed from user '{user.Email}' successfully!";
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        TempData["Error"] = error.Description;
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Users), new { roleId });
        }

        // ========================
        // Permissions Management
        // ========================

        public async Task<IActionResult> Permissions(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var role = await roleService.GetRoleByIdAsync(id);
            if (role == null)
                return NotFound();

            var permissions = await roleService.GetRolePermissionsAsync(role.Name!);
            var allPermissions = GetAvailablePermissions();

            ViewBag.Role = role;
            ViewBag.Permissions = permissions;
            ViewBag.AllPermissions = allPermissions;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPermission(string roleId, string permission)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var role = await roleService.GetRoleByIdAsync(roleId);
                if (role == null)
                {
                    TempData["Error"] = "Role not found";
                    return RedirectToAction(nameof(Index));
                }

                var result = await roleService.AddPermissionToRoleAsync(role.Name!, permission);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Permission '{permission}' added to role '{role.Name}'!";
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        TempData["Error"] = error.Description;
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Permissions), new { id = roleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePermission(string roleId, string permission)
        {
            var (userId, userName) = await GetCurrentUserAsync();

            try
            {
                var role = await roleService.GetRoleByIdAsync(roleId);
                if (role == null)
                {
                    TempData["Error"] = "Role not found";
                    return RedirectToAction(nameof(Index));
                }

                var result = await roleService.RemovePermissionFromRoleAsync(role.Name!, permission);

                if (result.Succeeded)
                {
                    TempData["Success"] = $"Permission '{permission}' removed from role '{role.Name}'!";
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        TempData["Error"] = error.Description;
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Permissions), new { id = roleId });
        }

        private List<string> GetAvailablePermissions()
        {
            return new List<string>
            {
                "View Employees",
                "Create Employees",
                "Edit Employees",
                "Delete Employees",
                "View Salaries",
                "Create Salaries",
                "Edit Salaries",
                "Delete Salaries",
                "View Commissions",
                "Create Commissions",
                "Edit Commissions",
                "Delete Commissions",
                "View Bonuses",
                "Create Bonuses",
                "Edit Bonuses",
                "Delete Bonuses",
                "View Deductions",
                "Create Deductions",
                "Edit Deductions",
                "Delete Deductions",
                "View Attendance",
                "Create Attendance",
                "Edit Attendance",
                "Delete Attendance",
                "View Reports",
                "Export Reports",
                "Manage Users",
                "Manage Roles",
                "View Audit Logs",
                "System Settings"
            };
        }
    }
}