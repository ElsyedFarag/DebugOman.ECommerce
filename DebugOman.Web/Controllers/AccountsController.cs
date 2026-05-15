using DebugOman.Application.DTOs.Account;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Claims;

namespace DebugOman.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly ILogger<AccountsController> _logger;

        public AccountsController(IAccountService accountService,
            ILogger<AccountsController> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            try
            {
                var result = await _accountService.RegisterAsync(registerDto);
                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Account created successfully!"
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Registration failed due to invalid input.");
                return BadRequest(new ErrorResponse
                {
                    StatusCode = 400,
                    Message = ex.Message,
                    ErrorType = "ValidationError",
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during registration.");

                // Check for specific error messages
                if (ex.Message.Contains("email address is already registered"))
                {
                    return Conflict(new ErrorResponse
                    {
                        StatusCode = 409,
                        Message = ex.Message,
                        ErrorType = "DuplicateEmail",
                        Timestamp = DateTime.UtcNow
                    });
                }

                if (ex.Message.Contains("Password"))
                {
                    return BadRequest(new ErrorResponse
                    {
                        StatusCode = 400,
                        Message = ex.Message,
                        ErrorType = "PasswordError",
                        Timestamp = DateTime.UtcNow
                    });
                }

                return StatusCode(500, new ErrorResponse
                {
                    StatusCode = 500,
                    Message = "An unexpected error occurred. Please try again later.",
                    ErrorType = "ServerError",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            try
            {
                var result = await _accountService.LoginAsync(loginDto);
                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Login successful!"
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Login failed due to invalid input.");
                return BadRequest(new ErrorResponse
                {
                    StatusCode = 400,
                    Message = ex.Message,
                    ErrorType = "ValidationError",
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Login failed due to invalid credentials.");

                // Return specific error messages
                if (ex.Message.Contains("No account found"))
                {
                    return Unauthorized(new ErrorResponse
                    {
                        StatusCode = 401,
                        Message = ex.Message,
                        ErrorType = "UserNotFound",
                        Timestamp = DateTime.UtcNow
                    });
                }

                if (ex.Message.Contains("deactivated"))
                {
                    return Unauthorized(new ErrorResponse
                    {
                        StatusCode = 401,
                        Message = ex.Message,
                        ErrorType = "AccountDeactivated",
                        Timestamp = DateTime.UtcNow
                    });
                }

                if (ex.Message.Contains("locked"))
                {
                    return Unauthorized(new ErrorResponse
                    {
                        StatusCode = 401,
                        Message = ex.Message,
                        ErrorType = "AccountLocked",
                        Timestamp = DateTime.UtcNow
                    });
                }

                if (ex.Message.Contains("Incorrect password"))
                {
                    return Unauthorized(new ErrorResponse
                    {
                        StatusCode = 401,
                        Message = ex.Message,
                        ErrorType = "InvalidPassword",
                        Timestamp = DateTime.UtcNow
                    });
                }

                return Unauthorized(new ErrorResponse
                {
                    StatusCode = 401,
                    Message = "Invalid email or password. Please try again.",
                    ErrorType = "InvalidCredentials",
                    Timestamp = DateTime.UtcNow
                });
            }
        }


        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
        {
            try
            {
                var ipAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString();
                var result = await _accountService.RefreshTokenAsync(request.RefreshToken, ipAddress);

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Token refreshed successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Refresh token failed");
                return Unauthorized(new ErrorResponse
                {
                    StatusCode = 401,
                    Message = ex.Message,
                    ErrorType = "InvalidRefreshToken",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        [HttpPost("revoke-refresh-token")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] // تحديد JWT فقط
        public async Task<IActionResult> RevokeRefreshToken([FromBody] RevokeRefreshTokenRequestDto request)
        {
            try
            {
                var ipAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString();
                await _accountService.RevokeRefreshTokenAsync(request.RefreshToken, ipAddress);

                return Ok(new
                {
                    success = true,
                    message = "Refresh token revoked successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new ErrorResponse
                {
                    StatusCode = 400,
                    Message = ex.Message,
                    ErrorType = "RevokeFailed",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                await _accountService.LogoutAsync(userId);

                return Ok(new
                {
                    success = true,
                    message = "Logged out successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new ErrorResponse
                {
                    StatusCode = 400,
                    Message = ex.Message,
                    ErrorType = "LogoutFailed",
                    Timestamp = DateTime.UtcNow
                });
            }
        }
        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto request)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new ErrorResponse
                    {
                        StatusCode = 401,
                        Message = "User not authenticated",
                        ErrorType = "Unauthorized",
                        Timestamp = DateTime.UtcNow
                    });

                var result = await _accountService.UpdateProfileAsync(userId, request);

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = result.Id,
                        email = result.Email,
                        name = result.Name,
                        createdAt = result.CreatedAt
                    },
                    message = "Profile updated successfully"
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new ErrorResponse
                {
                    StatusCode = 400,
                    Message = ex.Message,
                    ErrorType = "ValidationError",
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                return StatusCode(500, new ErrorResponse
                {
                    StatusCode = 500,
                    Message = "Failed to update profile",
                    ErrorType = "ServerError",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

    }

    // DTOs
    public class RevokeRefreshTokenRequestDto
    {
        public string RefreshToken { get; set; }
    }
    // Error response DTO
    public class ErrorResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public string ErrorType { get; set; }
        public DateTime Timestamp { get; set; }
    }

}