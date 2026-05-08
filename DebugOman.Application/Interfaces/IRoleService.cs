using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DebugOman.Application.Interfaces
{
    public interface IRoleService
    {
        // Basic CRUD
        Task<IdentityResult> CreateRoleAsync(string roleName, string? description = null);
        Task<IdentityResult> UpdateRoleAsync(string roleId, string roleName, string? description = null);
        Task<IdentityResult> DeleteRoleAsync(string roleId);
        Task<IdentityRole?> GetRoleByIdAsync(string roleId);
        Task<IdentityRole?> GetRoleByNameAsync(string roleName);
        Task<IEnumerable<IdentityRole>> GetAllRolesAsync();

        // User Role Management
        Task<IdentityResult> AssignRoleToUserAsync(string userId, string roleName);
        Task<IdentityResult> RemoveRoleFromUserAsync(string userId, string roleName);
        Task<IList<string>> GetUserRolesAsync(string userId);
        Task<IList<ApplicationUser>> GetUsersInRoleAsync(string roleName);
        Task<bool> IsUserInRoleAsync(string userId, string roleName);

        // Permissions
        Task<bool> HasPermissionAsync(string userId, string permission);
        Task<IdentityResult> AddPermissionToRoleAsync(string roleName, string permission);
        Task<IdentityResult> RemovePermissionFromRoleAsync(string roleName, string permission);
        Task<IList<string>> GetRolePermissionsAsync(string roleName);

        // Statistics
        Task<int> GetRolesCountAsync();
        Task<Dictionary<string, int>> GetUsersPerRoleAsync();

        // Bulk Operations
        Task<IdentityResult> BulkAssignRolesAsync(string[] userIds, string roleName);
        Task<IdentityResult> BulkRemoveRolesAsync(string[] userIds, string roleName);
    }
}