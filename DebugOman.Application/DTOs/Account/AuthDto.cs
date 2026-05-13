namespace DebugOman.Application.DTOs.Account
{
    public class RefreshTokenRequestDto
    {
        public string RefreshToken { get; set; }
    }

    public class RefreshTokenResponseDto
    {
        public string Token { get; set; }
        public string RefreshToken { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    public class AuthDto
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string Name { get; set; }
        public string Token { get; set; }
        public string RefreshToken { get; set; }
        public DateTime TokenExpiresAt { get; set; }
        public List<string> Roles { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
