using DebugOman.Application.DTOs.Account;

namespace DebugOman.Application.Interfaces
{
    public interface IAccountService
    {
        Task<AuthDto> LoginAsync(LoginDto loginDto);
        Task<AuthDto> RegisterAsync(RegisterDto registerDto);

    }
}
