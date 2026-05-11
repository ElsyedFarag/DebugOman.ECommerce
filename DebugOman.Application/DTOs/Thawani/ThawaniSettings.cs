
namespace DebugOman.Application.DTOs.Thawani
{
    public class ThawaniSettings
    {
        public string Environment { get; set; } = "UAT";
        public UATConfig UAT { get; set; } = new();
        public ProductionConfig Production { get; set; } = new();
        public string SuccessUrl { get; set; } = string.Empty;
        public string CancelUrl { get; set; } = string.Empty;
        public int ExpireInMinutes { get; set; } = 1440;

        // خاصية محسوبة - تضمن وجود الشرطة المائلة
        public string BaseUrl
        {
            get
            {
                var url = Environment == "UAT" ? UAT.BaseUrl : Production.BaseUrl;
                return url?.TrimEnd('/') + "/";
            }
        }

        public string CheckoutUrl
        {
            get
            {
                return Environment == "UAT" ? UAT.CheckoutUrl : Production.CheckoutUrl;
            }
        }

        public string SecretKey
        {
            get
            {
                return Environment == "UAT" ? UAT.SecretKey : Production.SecretKey;
            }
        }

        public string PublishableKey
        {
            get
            {
                return Environment == "UAT" ? UAT.PublishableKey : Production.PublishableKey;
            }
        }

        public string WebhookSecret
        {
            get
            {
                return Environment == "UAT" ? UAT.WebhookSecret : Production.WebhookSecret;
            }
        }
    }

    public class UATConfig
    {
        public string BaseUrl { get; set; } = "https://uatcheckout.thawani.om/api/v1/";
        public string CheckoutUrl { get; set; } = "https://uatcheckout.thawani.om/pay";
        public string SecretKey { get; set; } = "rRQ26GcsZzoEhbrP2HZvLYDbn9C9et";
        public string PublishableKey { get; set; } = "HGvTMLDssJghr9tlN9gr4DVYt0qyBy";
        public string WebhookSecret { get; set; } = "whsec_AIeQV07NZrdHrCSRjosbjBeEqYfhEu";
    }

    public class ProductionConfig
    {
        public string BaseUrl { get; set; } = "https://checkout.thawani.om/api/v1/";
        public string CheckoutUrl { get; set; } = "https://checkout.thawani.om/pay";
        public string SecretKey { get; set; } = "erd5lFZaZRm7K80RJNECLejAuUBMFg";
        public string PublishableKey { get; set; } = "jke2Gnw8vuTPZZ6TDWuih22NiJZjBG";
        public string WebhookSecret { get; set; } = "whsec_AIeQV07NZrdHrCSRjosbjBeEqYfhEu";
    }

    public class ThawaniCheckoutRequest
    {
        public string ClientReferenceId { get; set; } = string.Empty;
        public string Mode { get; set; } = "payment";
        public List<ThawaniProduct> Products { get; set; } = new();
        public string SuccessUrl { get; set; } = string.Empty;
        public string CancelUrl { get; set; } = string.Empty;
        public int ExpireInMinutes { get; set; } = 1440;
        public Dictionary<string, string> Metadata { get; set; } = new();
    }

    public class ThawaniProduct
    {
        public string Name { get; set; } = string.Empty;
        public int UnitAmount { get; set; }
        public int Quantity { get; set; }
    }

    public class ThawaniResponse<T>
    {
        public bool Success { get; set; }
        public int Code { get; set; }
        public string Description { get; set; } = string.Empty;
        public T? Data { get; set; }
    }

    public class ThawaniCheckoutData
    {
        public string SessionId { get; set; } = string.Empty;
        public string ClientReferenceId { get; set; } = string.Empty;
        public string Invoice { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ExpireAt { get; set; }
    }

    public class ThawaniWebhookPayload
    {
        public string EventType { get; set; } = string.Empty;
        public ThawaniWebhookData? Data { get; set; }
    }

    public class ThawaniWebhookData
    {
        public string? SessionId { get; set; }
        public string? PaymentId { get; set; }
        public string? ClientReferenceId { get; set; }
        public string? Invoice { get; set; }
        public string? PaymentStatus { get; set; }
        public string? Status { get; set; }
        public string? Reason { get; set; }
        public string? MaskedCard { get; set; }
        public string? CardType { get; set; }
        public decimal? Amount { get; set; }
        public string? Activity { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    public static class ThawaniEventTypes
    {
        public const string CheckoutCreated = "checkout.created";
        public const string CheckoutCompleted = "checkout.completed";
        public const string PaymentSucceeded = "payment.succeeded";
        public const string PaymentPending = "payment.pending";
        public const string PaymentFailed = "payment.failed";
    }
}