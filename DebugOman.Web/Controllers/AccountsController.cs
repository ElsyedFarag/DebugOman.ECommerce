using DebugOman.Application.DTOs.Account;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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