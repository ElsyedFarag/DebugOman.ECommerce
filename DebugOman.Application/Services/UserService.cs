using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DebugOman.Application.Interfaces;
using System.Text;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace DebugOman.Application.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<UserService> _logger;

        public UserService(
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<UserService> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        // ========================
        // User Management
        // ========================

        public async Task<IdentityUser> GetByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        public async Task<IEnumerable<IdentityUser>> GetAllUsersAsync()
        {
            return await _userManager.Users.ToListAsync();
        }

        public async Task<IdentityResult> CreateUserAsync(IdentityUser user, string password, string role)
        {
            // Check if user already exists
            var existingUser = await _userManager.FindByEmailAsync(user.Email);
            if (existingUser != null)
                return IdentityResult.Failed(new IdentityError { Description = "User with this email already exists" });

            // Create user
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                return result;

            // Add to role
            if (!string.IsNullOrEmpty(role))
            {
                result = await _userManager.AddToRoleAsync(user, role);
                if (!result.Succeeded)
                {
                    // Rollback user creation if role assignment fails
                    await _userManager.DeleteAsync(user);
                    return result;
                }
            }

            _logger.LogInformation("User created: {Email} with role {Role}", user.Email, role);
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> UpdateUserAsync(IdentityUser user)
        {
            var existingUser = await _userManager.FindByIdAsync(user.Id);
            if (existingUser == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            existingUser.Email = user.Email;
            existingUser.UserName = user.UserName;
            existingUser.PhoneNumber = user.PhoneNumber;
            existingUser.EmailConfirmed = user.EmailConfirmed;
            existingUser.PhoneNumberConfirmed = user.PhoneNumberConfirmed;
            existingUser.LockoutEnabled = user.LockoutEnabled;

            var result = await _userManager.UpdateAsync(existingUser);
            if (result.Succeeded)
            {
                _logger.LogInformation("User updated: {Email}", user.Email);
            }
            return result;
        }

        public async Task<IdentityResult> DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                _logger.LogInformation("User deleted: {Email}", user.Email);
            }
            return result;
        }

        public async Task<IdentityResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            return await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        }

        public async Task<IdentityResult> ResetPasswordAsync(string userId, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            return await _userManager.ResetPasswordAsync(user, token, newPassword);
        }

        // ========================
        // Role Management
        // ========================

        public async Task<IEnumerable<IdentityRole>> GetAllRolesAsync()
        {
            return await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        }

        public async Task<IdentityResult> CreateRoleAsync(string roleName)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
                return IdentityResult.Failed(new IdentityError { Description = "Role already exists" });

            var role = new IdentityRole(roleName);
            var result = await _roleManager.CreateAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInformation("Role created: {RoleName}", roleName);
            }
            return result;
        }

        public async Task<IdentityResult> UpdateRoleAsync(string roleId, string newRoleName)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            role.Name = newRoleName;
            var result = await _roleManager.UpdateAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInformation("Role updated: {NewRoleName}", newRoleName);
            }
            return result;
        }

        public async Task<IdentityResult> DeleteRoleAsync(string roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found" });

            // Check if role has users
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
            if (usersInRole.Any())
                return IdentityResult.Failed(new IdentityError { Description = "Cannot delete role with assigned users" });

            var result = await _roleManager.DeleteAsync(role);
            if (result.Succeeded)
            {
                _logger.LogInformation("Role deleted: {RoleName}", role.Name);
            }
            return result;
        }

        public async Task<bool> RoleExistsAsync(string roleName)
        {
            return await _roleManager.RoleExistsAsync(roleName);
        }

        // ========================
        // User Roles
        // ========================

        public async Task<IList<string>> GetUserRolesAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new List<string>();

            return await _userManager.GetRolesAsync(user);
        }

        public async Task<IdentityResult> AddUserToRoleAsync(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            if (!await _roleManager.RoleExistsAsync(role))
                return IdentityResult.Failed(new IdentityError { Description = "Role does not exist" });

            var result = await _userManager.AddToRoleAsync(user, role);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} added to role {Role}", user.Email, role);
            }
            return result;
        }

        public async Task<IdentityResult> RemoveUserFromRoleAsync(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            var result = await _userManager.RemoveFromRoleAsync(user, role);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} removed from role {Role}", user.Email, role);
            }
            return result;
        }

        public async Task<IdentityResult> AddUserToRolesAsync(string userId, IEnumerable<string> roles)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            foreach (var role in roles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                    return IdentityResult.Failed(new IdentityError { Description = $"Role {role} does not exist" });
            }

            var result = await _userManager.AddToRolesAsync(user, roles);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} added to roles: {Roles}", user.Email, string.Join(", ", roles));
            }
            return result;
        }

        public async Task<IdentityResult> RemoveUserFromRolesAsync(string userId, IEnumerable<string> roles)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            var result = await _userManager.RemoveFromRolesAsync(user, roles);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} removed from roles: {Roles}", user.Email, string.Join(", ", roles));
            }
            return result;
        }

        // ========================
        // User Claims
        // ========================

        public async Task<IList<Claim>> GetUserClaimsAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new List<Claim>();

            var clams = await _userManager.GetClaimsAsync(user);

            return clams;
        }

        public async Task<IdentityResult> AddClaimAsync(string userId, IdentityUserClaim<string> claim)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            return await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim(claim.ClaimType, claim.ClaimValue));
        }

        public async Task<IdentityResult> RemoveClaimAsync(string userId, IdentityUserClaim<string> claim)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            return await _userManager.RemoveClaimAsync(user, new System.Security.Claims.Claim(claim.ClaimType, claim.ClaimValue));
        }

        // ========================
        // Search & Filter
        // ========================

        public async Task<IEnumerable<IdentityUser>> SearchUsersAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllUsersAsync();

            return await _userManager.Users
                .Where(u => u.Email.Contains(searchTerm) ||
                           u.UserName.Contains(searchTerm) ||
                           u.PhoneNumber.Contains(searchTerm))
                .ToListAsync();
        }

        public async Task<IEnumerable<IdentityUser>> GetUsersInRoleAsync(string role)
        {
            return await _userManager.GetUsersInRoleAsync(role);
        }

        public async Task<IEnumerable<IdentityUser>> GetActiveUsersAsync()
        {
            return await _userManager.Users
                .Where(u => !u.LockoutEnabled || u.LockoutEnd < DateTime.UtcNow)
                .ToListAsync();
        }

        // ========================
        // Statistics
        // ========================

        public async Task<int> GetTotalUsersCountAsync()
        {
            return await _userManager.Users.CountAsync();
        }

        public async Task<int> GetUsersCountInRoleAsync(string role)
        {
            var users = await _userManager.GetUsersInRoleAsync(role);
            return users.Count();
        }

        public async Task<Dictionary<string, int>> GetUsersByRoleStatisticsAsync()
        {
            var roles = await GetAllRolesAsync();
            var statistics = new Dictionary<string, int>();

            foreach (var role in roles)
            {
                var count = await GetUsersCountInRoleAsync(role.Name);
                statistics[role.Name] = count;
            }

            return statistics;
        }

        // ========================
        // Lockout Management
        // ========================

        public async Task<IdentityResult> LockUserAsync(string userId, int days)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            user.LockoutEnd = DateTime.UtcNow.AddDays(days);
            user.LockoutEnabled = true;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} locked for {Days} days", user.Email, days);
            }
            return result;
        }

        public async Task<IdentityResult> UnlockUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            user.LockoutEnd = null;
            user.LockoutEnabled = false;
            user.AccessFailedCount = 0;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} unlocked", user.Email);
            }
            return result;
        }

        public async Task<bool> IsUserLockedOutAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            return await _userManager.IsLockedOutAsync(user);
        }

        // ========================
        // Email Confirmation
        // ========================

        public async Task<IdentityResult> ConfirmEmailAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            user.EmailConfirmed = true;
            return await _userManager.UpdateAsync(user);
        }

        public async Task<bool> IsEmailConfirmedAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            return await _userManager.IsEmailConfirmedAsync(user);
        }

        // ========================
        // Password Management
        // ========================

        public async Task<bool> CheckPasswordAsync(string userId, string password)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            return await _userManager.CheckPasswordAsync(user, password);
        }

        public async Task<string> GeneratePasswordResetTokenAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return null;

            return await _userManager.GeneratePasswordResetTokenAsync(user);
        }

        // ========================
        // Bulk Operations
        // ========================

        public async Task<IdentityResult> BulkDeleteUsersAsync(IEnumerable<string> userIds)
        {
            var errors = new List<IdentityError>();

            foreach (var userId in userIds)
            {
                var result = await DeleteUserAsync(userId);
                if (!result.Succeeded)
                {
                    errors.AddRange(result.Errors);
                }
            }

            if (errors.Any())
                return IdentityResult.Failed(errors.ToArray());

            _logger.LogInformation("Bulk deleted {Count} users", userIds.Count());
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> BulkLockUsersAsync(IEnumerable<string> userIds, int days)
        {
            var errors = new List<IdentityError>();

            foreach (var userId in userIds)
            {
                var result = await LockUserAsync(userId, days);
                if (!result.Succeeded)
                {
                    errors.AddRange(result.Errors);
                }
            }

            if (errors.Any())
                return IdentityResult.Failed(errors.ToArray());

            _logger.LogInformation("Bulk locked {Count} users for {Days} days", userIds.Count(), days);
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> BulkUnlockUsersAsync(IEnumerable<string> userIds)
        {
            var errors = new List<IdentityError>();

            foreach (var userId in userIds)
            {
                var result = await UnlockUserAsync(userId);
                if (!result.Succeeded)
                {
                    errors.AddRange(result.Errors);
                }
            }

            if (errors.Any())
                return IdentityResult.Failed(errors.ToArray());

            _logger.LogInformation("Bulk unlocked {Count} users", userIds.Count());
            return IdentityResult.Success;
        }

        // ========================
        // Export
        // ========================

        public async Task<byte[]> ExportUsersToExcelAsync()
        {
            var users = await GetAllUsersAsync();
            var csv = new StringBuilder();

            csv.AppendLine("Id,Email,UserName,PhoneNumber,EmailConfirmed,PhoneNumberConfirmed,LockoutEnabled,LockoutEnd,AccessFailedCount");

            foreach (var user in users)
            {
                csv.AppendLine($"\"{user.Id}\",\"{user.Email}\",\"{user.UserName}\",\"{user.PhoneNumber}\",{user.EmailConfirmed},{user.PhoneNumberConfirmed},{user.LockoutEnabled},\"{user.LockoutEnd}\",{user.AccessFailedCount}");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }
    }
}