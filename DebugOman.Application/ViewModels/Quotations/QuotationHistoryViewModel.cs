using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationHistoryViewModel
    {
        public int Id { get; set; }
        public int QuotationId { get; set; }
        public QuotationStatus PreviousStatus { get; set; }
        public QuotationStatus NewStatus { get; set; }
        public string? ChangeNote { get; set; }
        public string? ChangedBy { get; set; }
        public DateTime ChangedAt { get; set; }
        public string? IpAddress { get; set; }

        public string PreviousStatusName => PreviousStatus.ToString();
        public string NewStatusName => NewStatus.ToString();
        public string FormattedDate => ChangedAt.ToString("yyyy-MM-dd HH:mm:ss");

        public string GetStatusBadgeClass(QuotationStatus status)
        {
            return status switch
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
    }
}
