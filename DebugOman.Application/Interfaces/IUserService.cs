using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace DebugOman.Application.Interfaces
{
    public interface IUserService
    {
        // User Management
        Task<ApplicationUser> GetByIdAsync(string userId);
        Task<IEnumerable<ApplicationUser>> GetAllUsersAsync();
        Task<IdentityResult> CreateUserAsync(ApplicationUser user, string password, string role);
        Task<IdentityResult> UpdateUserAsync(ApplicationUser user);
        Task<IdentityResult> DeleteUserAsync(string userId);
        Task<IdentityResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
        Task<IdentityResult> ResetPasswordAsync(string userId, string newPassword);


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
        Task<IEnumerable<ApplicationUser>> SearchUsersAsync(string searchTerm);
        Task<IEnumerable<ApplicationUser>> GetUsersInRoleAsync(string role);
        Task<IEnumerable<ApplicationUser>> GetActiveUsersAsync();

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