using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DebugOman.Application.Interfaces
{
    public interface IJwtService
    {
        string GenerateToken(ApplicationUser user, IList<string> roles);
    }
}
