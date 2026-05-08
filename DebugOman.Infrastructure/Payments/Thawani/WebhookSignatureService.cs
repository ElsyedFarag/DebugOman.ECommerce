using System.Security.Cryptography;
using System.Text;

namespace DebugOman.Infrastructure.Payments.Thawani
{
    public static class WebhookSignatureService
    {
        public static bool VerifySignature(string body, string timestamp, string signature, string webhookSecret)
        {
            try
            {
                if (string.IsNullOrEmpty(body) || string.IsNullOrEmpty(timestamp) ||
                    string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(webhookSecret))
                {
                    return false;
                }

                var payloadToVerify = body + "-" + timestamp;

                using var hmac = new HMACSHA256(Encoding.ASCII.GetBytes(webhookSecret));
                var computedHash = hmac.ComputeHash(Encoding.ASCII.GetBytes(payloadToVerify));
                var computedSignature = BitConverter.ToString(computedHash).Replace("-", "").ToLower();

                return string.Equals(computedSignature, signature, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                return false;
            }
        }
    }
}