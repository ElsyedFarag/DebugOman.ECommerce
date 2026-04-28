using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationDetailsViewModel
    {
        public int Id { get; set; }
        public string QuotationNumber { get; set; } = string.Empty;
        public QuotationType Type { get; set; }

        // Customer
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }

        // Sales Person
        public int? SalesPersonId { get; set; }
        public string? SalesPersonName { get; set; }

        // Dates
        public DateTime QuotationDate { get; set; }
        public DateTime ValidUntil { get; set; }
        public DateTime? SentDate { get; set; }
        public DateTime? AcceptedDate { get; set; }
        public DateTime? RejectedDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        // Status
        public QuotationStatus Status { get; set; }

        // Financial
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal DiscountPercentage { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TaxRate { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal TotalAmount { get; set; }

        // Notes
        public string? CustomerNotes { get; set; }
        public string? InternalNotes { get; set; }
        public string? TermsAndConditions { get; set; }
        public string? PaymentTerms { get; set; }
        public string? DeliveryTerms { get; set; }
        public string? DeliveryAddress { get; set; }

        // Items
        public List<QuotationItemViewModel> Items { get; set; } = new();

        // History
        public List<QuotationHistoryViewModel> Histories { get; set; } = new();

        // Metadata
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Helper methods
        public bool IsValid => ValidUntil >= DateTime.UtcNow;
        public bool CanBeConvertedToOrder => Status == QuotationStatus.Accepted && IsValid;
        public bool IsExpired => ValidUntil < DateTime.UtcNow && Status != QuotationStatus.Expired;
        public int DaysRemaining => IsValid ? (ValidUntil - DateTime.UtcNow).Days : 0;

        public string GetStatusBadgeClass()
        {
            return Status switch
            {
                QuotationStatus.Draft => "secondary",
                QuotationStatus.Sent => "info",
                QuotationStatus.Viewed => "primary",
                QuotationStatus.Negotiating => "warning",
                QuotationStatus.Accepted => "success",
                QuotationStatus.Rejected => "danger",
                QuotationStatus.Expired => "dark",
                QuotationStatus.Converted => "success",
                QuotationStatus.Cancelled => "danger",
                _ => "secondary"
            };
        }

        public string GetStatusIcon()
        {
            return Status switch
            {
                QuotationStatus.Draft => "bi-pencil-square",
                QuotationStatus.Sent => "bi-envelope-paper",
                QuotationStatus.Viewed => "bi-eye",
                QuotationStatus.Negotiating => "bi-chat-dots",
                QuotationStatus.Accepted => "bi-check-circle",
                QuotationStatus.Rejected => "bi-x-circle",
                QuotationStatus.Expired => "bi-clock-history",
                QuotationStatus.Converted => "bi-arrow-repeat",
                QuotationStatus.Cancelled => "bi-ban",
                _ => "bi-question-circle"
            };
        }
    }
}
