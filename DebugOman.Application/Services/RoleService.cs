using System.Security.Claims;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class RoleService : IRoleService
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditLogService _auditLogService;

        public RoleService(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IAuditLogService auditLogService)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _auditLogService = auditLogService;
        }


        // Basic CRUD
        public async Task<IdentityResult> CreateRoleAsync(string roleName, string? description = null)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
                return IdentityResult.Failed(new IdentityError { Description = "Role already exists" });

            var role = new IdentityRole { Name = roleName, NormalizedName = roleName.ToUpper() };
            return await _roleManager.CreateAsync(role);
        }

        public async Task<IdentityResult> UpdateRoleAsync(string roleId, string roleName, string? description = null)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            role.Name = roleName;
            role.NormalizedName = roleName.ToUpper();

            return await _roleManager.UpdateAsync(role);
        }

        public async Task<IdentityResult> DeleteRoleAsync(string roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            return await _roleManager.DeleteAsync(role);
        }

        public async Task<IdentityRole?> GetRoleByIdAsync(string roleId)
        {
            return await _roleManager.FindByIdAsync(roleId);
        }

        public async Task<IdentityRole?> GetRoleByNameAsync(string roleName)
        {
            return await _roleManager.FindByNameAsync(roleName);
        }

        public async Task<IEnumerable<IdentityRole>> GetAllRolesAsync()
        {
            return await _roleManager.Roles.ToListAsync();
        }

        // User Role Management
        public async Task<IdentityResult> AssignRoleToUserAsync(string userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            if (!await _roleManager.RoleExistsAsync(roleName))
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            return await _userManager.AddToRoleAsync(user, roleName);
        }

        public async Task<IdentityResult> RemoveRoleFromUserAsync(string userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            return await _userManager.RemoveFromRoleAsync(user, roleName);
        }

        public async Task<IList<string>> GetUserRolesAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new List<string>();

            return await _userManager.GetRolesAsync(user);
        }

        public async Task<IList<ApplicationUser>> GetUsersInRoleAsync(string roleName)
        {
            var users = await _userManager.GetUsersInRoleAsync(roleName);
            return users.ToList();
        }

        public async Task<bool> IsUserInRoleAsync(string userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            return await _userManager.IsInRoleAsync(user, roleName);
        }

        // Permissions (Store as claims)
        public async Task<bool> HasPermissionAsync(string userId, string permission)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            var claims = await _userManager.GetClaimsAsync(user);
            return claims.Any(c => c.Type == "Permission" && c.Value == permission);
        }

        public async Task<IdentityResult> AddPermissionToRoleAsync(string roleName, string permission)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            var claim = new Claim("Permission", permission);
            return await _roleManager.AddClaimAsync(role, claim);
        }

        public async Task<IdentityResult> RemovePermissionFromRoleAsync(string roleName, string permission)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            var claims = await _roleManager.GetClaimsAsync(role);
            var claim = claims.FirstOrDefault(c => c.Type == "Permission" && c.Value == permission);

            if (claim == null)
                return IdentityResult.Success;

            return await _roleManager.RemoveClaimAsync(role, claim);
        }

        public async Task<IList<string>> GetRolePermissionsAsync(string roleName)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null)
                return new List<string>();

            var claims = await _roleManager.GetClaimsAsync(role);
            return claims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();
        }

        // Statistics
        public async Task<int> GetRolesCountAsync()
        {
            return await _roleManager.Roles.CountAsync();
        }

        public async Task<Dictionary<string, int>> GetUsersPerRoleAsync()
        {
            var result = new Dictionary<string, int>();
            var roles = await _roleManager.Roles.ToListAsync();

            foreach (var role in roles)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                result[role.Name!] = usersInRole.Count;
            }

            return result;
        }

        // Bulk Operations
        public async Task<IdentityResult> BulkAssignRolesAsync(string[] userIds, string roleName)
        {
            foreach (var userId in userIds)
            {
                var result = await AssignRoleToUserAsync(userId, roleName);
                if (!result.Succeeded)
                    return result;
            }
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> BulkRemoveRolesAsync(string[] userIds, string roleName)
        {
            foreach (var userId in userIds)
            {
                var result = await RemoveRoleFromUserAsync(userId, roleName);
                if (!result.Succeeded)
                    return result;
            }
            return IdentityResult.Success;
        }
    }
}