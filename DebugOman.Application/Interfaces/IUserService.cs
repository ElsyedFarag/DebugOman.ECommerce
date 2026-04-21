using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace DebugOman.Application.Interfaces
{
    public interface IUserService
    {
        // User Management
        Task<IdentityUser> GetByIdAsync(string userId);
        Task<IEnumerable<IdentityUser>> GetAllUsersAsync();
        Task<IdentityResult> CreateUserAsync(IdentityUser user, string password, string role);
        Task<IdentityResult> UpdateUserAsync(IdentityUser user);
        Task<IdentityResult> DeleteUserAsync(string userId);
        Task<IdentityResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
        Task<IdentityResult> ResetPasswordAsync(string userId, string newPassword);

        // Role Management
        Task<IEnumerable<IdentityRole>> GetAllRolesAsync();
        Task<IdentityResult> CreateRoleAsync(string roleName);
        Task<IdentityResult> UpdateRoleAsync(string roleId, string newRoleName);
        Task<IdentityResult> DeleteRoleAsync(string roleId);
        Task<bool> RoleExistsAsync(string roleName);

        // User Roles
        Task<IList<string>> GetUserRolesAsync(string userId);
        Task<IdentityResult> AddUserToRoleAsync(string userId, string role);
        Task<IdentityResult> RemoveUserFromRoleAsync(string userId, string role);
        Task<IdentityResult> AddUserToRolesAsync(string userId, IEnumerable<string> roles);
        Task<IdentityResult> RemoveUserFromRolesAsync(string userId, IEnumerable<string> roles);

        // User Claims
        Task<IList<Claim>> GetUserClaimsAsync(string userId);
        Task<IdentityResult> AddClaimAsync(string userId, IdentityUserClaim<string> claim);
        Task<IdentityResult> RemoveClaimAsync(string userId, IdentityUserClaim<string> claim);

        // Search & Filter
        Task<IEnumerable<IdentityUser>> SearchUsersAsync(string searchTerm);
        Task<IEnumerable<IdentityUser>> GetUsersInRoleAsync(string role);
        Task<IEnumerable<IdentityUser>> GetActiveUsersAsync();

        // Statistics
        Task<int> GetTotalUsersCountAsync();
        Task<int> GetUsersCountInRoleAsync(string role);
        Task<Dictionary<string, int>> GetUsersByRoleStatisticsAsync();

        // Lockout Management
        Task<IdentityResult> LockUserAsync(string userId, int days);
        Task<IdentityResult> UnlockUserAsync(string userId);
        Task<bool> IsUserLockedOutAsync(string userId);

        // Email Confirmation
        Task<IdentityResult> ConfirmEmailAsync(string userId);
        Task<bool> IsEmailConfirmedAsync(string userId);

        // Password Management
        Task<bool> CheckPasswordAsync(string userId, string password);
        Task<string> GeneratePasswordResetTokenAsync(string userId);

        // Bulk Operations
        Task<IdentityResult> BulkDeleteUsersAsync(IEnumerable<string> userIds);
        Task<IdentityResult> BulkLockUsersAsync(IEnumerable<string> userIds, int days);
        Task<IdentityResult> BulkUnlockUsersAsync(IEnumerable<string> userIds);

        // Export
        Task<byte[]> ExportUsersToExcelAsync();
    }
}