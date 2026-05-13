
namespace DebugOman.Domain.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string Name { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Customer? Customer { get; set; }
        public virtual ICollection<RefreshToken> RefreshTokens { get; set; }

    }
}
