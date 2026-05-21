using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Application.Helpers.Settings;
using Microsoft.Extensions.Logging;

namespace DebugOman.Infrastructure.Services.Email
{
    public sealed class EmailService(
       IOptions<EmailSettings> options,
       ILogger<EmailService> logger)
       : IEmailService
    {
        private readonly EmailSettings _settings = options.Value;

        public Task SendQuotationEmailAsync(
            string toEmail,
            string toName,
            string quotationNumber,
            DateTime validUntil,
            decimal totalAmount,
            byte[] pdfAttachment)
        {
            var subject = $"Quotation {quotationNumber} from DebugOman";
            var htmlBody = BuildQuotationHtml(toName, quotationNumber, validUntil, totalAmount);

            return SendAsync(
                toEmail,
                toName,
                subject,
                htmlBody,
                pdfAttachment,
                $"Quotation-{quotationNumber}.pdf");
        }

        public async Task SendAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            byte[]? attachment = null,
            string? attachmentName = null)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
                message.To.Add(new MailboxAddress(toName, toEmail));
                message.Subject = subject;

                var builder = new BodyBuilder { HtmlBody = htmlBody };

                if (attachment != null && attachmentName != null)
                    builder.Attachments.Add(
                        attachmentName,
                        attachment,
                        new ContentType("application", "pdf"));

                message.Body = builder.ToMessageBody();

                using var client = new SmtpClient();

                var secureOption = _settings.UseSsl
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTlsWhenAvailable;

                await client.ConnectAsync(_settings.Host, _settings.Port, secureOption);
                await client.AuthenticateAsync(_settings.UserName, _settings.Password);
                await client.SendAsync(message);
                await client.DisconnectAsync(quit: true);

                logger.LogInformation(
                    "Email sent to {Email} — Subject: {Subject}", toEmail, subject);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send email to {Email}", toEmail);
                throw;
            }
        }

        private static string BuildQuotationHtml(
            string toName,
            string quotationNumber,
            DateTime validUntil,
            decimal totalAmount)
        {
            var sb = new StringBuilder();

            sb.Append("<!DOCTYPE html>");
            sb.Append("<html lang=\"en\">");
            sb.Append("<head>");
            sb.Append("<meta charset=\"utf-8\"/>");
            sb.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"/>");
            sb.Append("<style>");
            sb.Append("body{font-family:Arial,sans-serif;background:#f4f4f4;margin:0;padding:0}");
            sb.Append(".wrapper{max-width:600px;margin:30px auto;background:#fff;border-radius:8px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08)}");
            sb.Append(".header{background:#212529;padding:28px 32px;text-align:center}");
            sb.Append(".header h1{color:#fff;margin:0;font-size:22px;letter-spacing:1px}");
            sb.Append(".header p{color:#adb5bd;margin:6px 0 0;font-size:13px}");
            sb.Append(".body{padding:32px;color:#333;line-height:1.6}");
            sb.Append(".card{background:#f8f9fa;border-radius:6px;padding:18px 24px;margin:20px 0}");
            sb.Append(".card table{width:100%;border-collapse:collapse}");
            sb.Append(".card td{padding:6px 0;font-size:14px}");
            sb.Append(".card td:last-child{text-align:right;font-weight:bold}");
            sb.Append(".total{font-size:18px;color:#212529}");
            sb.Append(".footer{background:#f8f9fa;padding:20px 32px;text-align:center;font-size:12px;color:#6c757d}");
            sb.Append("</style>");
            sb.Append("</head>");
            sb.Append("<body>");
            sb.Append("<div class=\"wrapper\">");

            // Header
            sb.Append("<div class=\"header\">");
            sb.Append("<h1>DebugOman</h1>");
            sb.Append("<p>Your trusted technology partner</p>");
            sb.Append("</div>");

            // Body
            sb.Append("<div class=\"body\">");
            sb.AppendFormat("<p>Dear <strong>{0}</strong>,</p>", toName);
            sb.AppendFormat(
                "<p>Thank you for your interest. Please find attached your quotation <strong>{0}</strong>.</p>",
                quotationNumber);

            sb.Append("<div class=\"card\">");
            sb.Append("<table>");
            sb.AppendFormat(
                "<tr><td>Quotation Number</td><td>{0}</td></tr>",
                quotationNumber);
            sb.AppendFormat(
                "<tr><td>Valid Until</td><td>{0}</td></tr>",
                validUntil.ToString("dd MMMM yyyy"));
            sb.AppendFormat(
                "<tr><td style=\"padding-top:12px;font-size:15px\">Total Amount</td>" +
                "<td class=\"total\" style=\"padding-top:12px\">{0} OMR</td></tr>",
                totalAmount.ToString("F3"));
            sb.Append("</table>");
            sb.Append("</div>");

            sb.Append("<p>The PDF quotation is attached to this email. " +
                      "Please review it and don't hesitate to reach out if you have any questions.</p>");
            sb.AppendFormat(
                "<p>This quotation is valid until <strong>{0}</strong>.</p>",
                validUntil.ToString("dd MMMM yyyy"));
            sb.Append("</div>");

            // Footer
            sb.Append("<div class=\"footer\">");
            sb.Append("<p>DebugOman &mdash; Your Company Address Here</p>");
            sb.Append("<p>Phone: +968 XXXXXXXX | Email: info@debugoman.com</p>");
            sb.Append("<p style=\"margin-top:12px;font-size:11px\">" +
                      "This is an automated email. Please do not reply directly to this message.</p>");
            sb.Append("</div>");

            sb.Append("</div>");
            sb.Append("</body>");
            sb.Append("</html>");

            return sb.ToString();
        }

    }
}