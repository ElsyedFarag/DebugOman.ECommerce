using DebugOman.Application.DTOs.Account;
using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DebugOman.Application.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IJwtService _jwtService;
        private readonly IUnitOfWork _unitOfWork;
        public AccountService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IJwtService jwtService,
            RoleManager<IdentityRole> roleManager,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtService = jwtService;
            _roleManager = roleManager;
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
                throw new Exception("Email already exists.");

            // 3. Create user
            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                Name = dto.Name.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(" | ",
                    createResult.Errors.Select(e => e.Description));

                throw new Exception(errors);
            }

            // 4. Assign role (بدون check كل مرة)
            await _userManager.AddToRoleAsync(user, RoleConst.Customer);

            // 5. Create customer داخل Transaction
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var (firstName, lastName) = SplitName(dto.Name);

                var customer = new Customer
                {
                    IdentityUserId = user.Id,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = user.Email,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<Customer>().AddAsync(customer);
                await _unitOfWork.CommitAsync();
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }

            // 6. Generate token
            var roles = new List<string> { RoleConst.Customer };
            var token = _jwtService.GenerateToken(user, roles);

            // 7. Return DTO
            return new AuthDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Token = token,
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
            var token = _jwtService.GenerateToken(user, roles);

            return new AuthDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Token = token,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt
            };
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
            var lastName = parts.Length > 1 ? parts.Last() : "";

            return (firstName, lastName);
        }
    }
}