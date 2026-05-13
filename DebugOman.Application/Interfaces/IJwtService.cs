using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{

    public interface IJwtService
    {
        string GenerateToken(ApplicationUser user, IList<string> roles);
        string GenerateRefreshToken();
        (string Token, DateTime Expiry) GenerateAccessToken(ApplicationUser user, IList<string> roles);
        bool ValidateToken(string token);
        string GetUserIdFromToken(string token);
    }
}
