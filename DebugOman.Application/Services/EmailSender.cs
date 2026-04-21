using Microsoft.AspNetCore.Identity.UI.Services;

namespace DebugOman.Infrastructure.Services
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // Development only - no real email sending
            return Task.CompletedTask;
        }
    }
}