namespace DebugOman.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendQuotationEmailAsync(
            string toEmail,
            string toName,
            string quotationNumber,
            DateTime validUntil,
            decimal totalAmount,
            byte[] pdfAttachment
        );

        Task SendAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            byte[]? attachment = null,
            string? attachmentName = null
        );
    }
}
