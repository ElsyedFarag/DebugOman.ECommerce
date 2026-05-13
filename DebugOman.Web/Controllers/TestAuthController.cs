// DebugOman.Web/Controllers/TestAuthController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using DebugOman.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace DebugOman.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TestAuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _configuration;

        public TestAuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] TestRegisterDto dto)
        {
            try
            {
                Console.WriteLine($"=== REGISTER ATTEMPT: {dto.Email} ===");

                // Check if user exists
                var existingUser = await _userManager.FindByEmailAsync(dto.Email);
                if (existingUser != null)
                {
                    return BadRequest(new { message = "Email already exists" });
                }

                // Create user
                var user = new ApplicationUser
                {
                    UserName = dto.Email,
                    Email = dto.Email,
                    Name = dto.Name,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, dto.Password);

                if (!result.Succeeded)
                {
                    return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
                }

                // Add role
                await _userManager.AddToRoleAsync(user, "Customer");

                // Generate token
                var token = GenerateJwtToken(user);

                Console.WriteLine($"=== REGISTER SUCCESS: {dto.Email} ===");

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = user.Id,
                        email = user.Email,
                        name = user.Name,
                        token = token
                    },
                    message = "Registration successful!"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== REGISTER ERROR: {ex.Message} ===");
                Console.WriteLine(ex.StackTrace);
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] TestLoginDto dto)
        {
            try
            {
                Console.WriteLine($"=== LOGIN ATTEMPT: {dto.Email} ===");

                var user = await _userManager.FindByEmailAsync(dto.Email);
                if (user == null)
                {
                    Console.WriteLine($"=== User not found: {dto.Email} ===");
                    return Unauthorized(new { message = "Invalid email or password" });
                }

                var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);

                if (!result.Succeeded)
                {
                    Console.WriteLine($"=== Invalid password for: {dto.Email} ===");
                    return Unauthorized(new { message = "Invalid email or password" });
                }

                var token = GenerateJwtToken(user);
                var roles = await _userManager.GetRolesAsync(user);

                Console.WriteLine($"=== LOGIN SUCCESS: {dto.Email} ===");

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = user.Id,
                        email = user.Email,
                        name = user.Name,
                        token = token,
                        roles = roles.ToList()
                    },
                    message = "Login successful!"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== LOGIN ERROR: {ex.Message} ===");
                Console.WriteLine(ex.StackTrace);
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { message = "Test API is working!", timestamp = DateTime.UtcNow });
        }

        private string GenerateJwtToken(ApplicationUser user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = jwtSettings["Key"] ?? "DebugOman_Secret_Key_2024_Minimum_32_Characters_Here!!";
            var issuer = jwtSettings["Issuer"] ?? "DebugOman";
            var audience = jwtSettings["Audience"] ?? "DebugOmanUsers";

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("name", user.Name ?? ""),
                new Claim("userId", user.Id)
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class TestRegisterDto
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class TestLoginDto
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
}