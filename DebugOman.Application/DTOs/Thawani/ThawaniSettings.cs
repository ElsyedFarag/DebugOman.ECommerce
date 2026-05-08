using System.Text.Json.Serialization;

namespace DebugOman.Application.DTOs.Thawani
{
    public class ThawaniSettings
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string CheckoutUrl { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string PublishableKey { get; set; } = string.Empty;
        public string WebhookSecret { get; set; } = string.Empty;
        public int ExpireInMinutes { get; set; } = 1440;
        public string SuccessUrl { get; set; } = string.Empty;
        public string CancelUrl { get; set; } = string.Empty;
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