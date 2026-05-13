using DebugOman.Application.DTOs.Account;
using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IJwtService _jwtService;
        private readonly IUnitOfWork _unitOfWork;

        public AccountService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IJwtService jwtService,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtService = jwtService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthDto> RegisterAsync(RegisterDto dto)
        {
            // 1. Basic Validation
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            dto.Email = dto.Email?.Trim().ToLower();

            // 2. Check if user exists
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null)
                throw new Exception("This email address is already registered. Please login instead.");

            var (firstName, lastName) = SplitName(dto.Name);

            // 3. Create user
            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                Name = dto.Name.Trim(),
                CreatedAt = DateTime.UtcNow,
                Customer = new Customer
                {
                    FirstName = firstName,
                    LastName = lastName,
                    Email = dto.Email,
                    CreatedAt = DateTime.UtcNow
                }
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(" | ",
                    createResult.Errors.Select(e => e.Description));
                throw new Exception(errors);
            }

            // 4. Assign role
            await _userManager.AddToRoleAsync(user, RoleConst.Customer);

            // 5. Generate tokens
            var roles = new List<string> { RoleConst.Customer };
            var (accessToken, expiry) = _jwtService.GenerateAccessToken(user, roles);
            var refreshToken = _jwtService.GenerateRefreshToken();

            // 6. Save refresh token
            await SaveRefreshToken(user.Id, refreshToken, ipAddress: "Registration");

            // 7. Return DTO
            return new AuthDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Token = accessToken,
                RefreshToken = refreshToken,
                TokenExpiresAt = expiry,
                Roles = roles,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task<AuthDto> LoginAsync(LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
                throw new ArgumentException("Email address is required.");

            if (string.IsNullOrWhiteSpace(dto.Password))
                throw new ArgumentException("Password is required.");

            if (!IsValidEmail(dto.Email))
                throw new ArgumentException("Please enter a valid email address.");

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                throw new Exception("No account found with this email address. Please check your email or sign up.");

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                    throw new Exception("Your account has been locked due to multiple failed attempts. Please try again later.");

                if (result.IsNotAllowed)
                    throw new Exception("Your account is not yet confirmed. Please check your email to confirm your account.");

                throw new Exception("Incorrect password. Please try again or click 'Forgot Password' to reset it.");
            }

            var roles = await _userManager.GetRolesAsync(user);
            var (accessToken, expiry) = _jwtService.GenerateAccessToken(user, roles);
            var refreshToken = _jwtService.GenerateRefreshToken();

            await RevokeOldRefreshTokens(user.Id);
            await SaveRefreshToken(user.Id, refreshToken, ipAddress: "Login");

            return new AuthDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Token = accessToken,
                RefreshToken = refreshToken,
                TokenExpiresAt = expiry,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt
            };
        }

        public async Task<RefreshTokenResponseDto> RefreshTokenAsync(string refreshToken, string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new ArgumentException("Refresh token is required");

            var storedToken = await _unitOfWork.Repository<RefreshToken>()
                .Query()
                .Include(rt => rt.User)
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

            if (storedToken == null)
                throw new Exception("Invalid refresh token");

            if (storedToken.IsRevoked || storedToken.ExpiryDate <= DateTime.UtcNow)
                throw new Exception("Refresh token has been revoked or expired");

            var user = storedToken.User;
            var roles = await _userManager.GetRolesAsync(user);

            var (newAccessToken, expiry) = _jwtService.GenerateAccessToken(user, roles);
            var newRefreshToken = _jwtService.GenerateRefreshToken();

            storedToken.RevokedAt = DateTime.UtcNow;
            storedToken.RevokedByIp = ipAddress ?? "Unknown";
            storedToken.ReplacedByToken = newRefreshToken;
            storedToken.IsRevoked = true;

            await _unitOfWork.SaveChangesAsync();

            await SaveRefreshToken(user.Id, newRefreshToken, ipAddress ?? "Refresh");

            return new RefreshTokenResponseDto
            {
                Token = newAccessToken,
                RefreshToken = newRefreshToken,
                ExpiresAt = expiry
            };
        }

        public async Task RevokeRefreshTokenAsync(string refreshToken, string ipAddress)
        {
            var storedToken = await _unitOfWork.Repository<RefreshToken>()
                .Query()
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

            if (storedToken != null && !storedToken.IsRevoked && storedToken.ExpiryDate > DateTime.UtcNow)
            {
                storedToken.RevokedAt = DateTime.UtcNow;
                storedToken.RevokedByIp = ipAddress ?? "Unknown";
                storedToken.ReplacedByToken = string.Empty;
                storedToken.IsRevoked = true;
                await _unitOfWork.SaveChangesAsync();
            }
        }
        public async Task LogoutAsync(string userId)
        {
            if (!string.IsNullOrEmpty(userId))
            {
                await RevokeOldRefreshTokens(userId);
            }
        }

        private async Task SaveRefreshToken(string userId, string refreshToken, string ipAddress)
        {
            var token = new RefreshToken
            {
                Token = refreshToken,
                UserId = userId,
                ExpiryDate = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                CreatedByIp = ipAddress ?? "Unknown",
                ReplacedByToken = string.Empty,
                RevokedAt = null,
                RevokedByIp = null,
                IsRevoked = false 
            };

            await _unitOfWork.Repository<RefreshToken>()
                .AddAsync(token);
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task RevokeOldRefreshTokens(string userId)
        {
            var tokens = await _unitOfWork.Repository<RefreshToken>()
                .Query()
                .Where(rt => rt.UserId == userId && !rt.IsRevoked && rt.ExpiryDate > DateTime.UtcNow)
                .ToListAsync();

            foreach (var token in tokens)
            {
                token.RevokedAt = DateTime.UtcNow;
                token.ReplacedByToken = string.Empty;
                token.IsRevoked = true;
            }

            if (tokens.Any())
            {
                await _unitOfWork.SaveChangesAsync();
            }
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        public (string FirstName, string LastName) SplitName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return (string.Empty, string.Empty);

            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var firstName = parts.First();
            var lastName = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : "";
            return (firstName, lastName);
        }
    }
}