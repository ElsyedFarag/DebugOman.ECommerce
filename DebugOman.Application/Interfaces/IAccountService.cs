using DebugOman.Application.DTOs.Account;

namespace DebugOman.Application.Interfaces
{
    public interface IAccountService
    {
        Task<AuthDto> RegisterAsync(RegisterDto dto);
        Task<AuthDto> LoginAsync(LoginDto dto);
        Task<AuthDto> UpdateProfileAsync(string userId, UpdateProfileDto dto);
        Task<RefreshTokenResponseDto> RefreshTokenAsync(string refreshToken, string ipAddress);
        Task RevokeRefreshTokenAsync(string refreshToken, string ipAddress);
        Task LogoutAsync(string userId);
    }
    public class UpdateProfileDto
    {
        public string? Name { get; set; }
    }
}
