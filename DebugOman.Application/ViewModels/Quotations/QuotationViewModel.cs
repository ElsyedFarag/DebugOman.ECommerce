using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationViewModel
    {
        public int Id { get; set; }
        public string QuotationNumber { get; set; } = string.Empty;
        public DateTime QuotationDate { get; set; }
        public DateTime ValidUntil { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string SalesPersonName { get; set; } = string.Empty;
        public QuotationType Type { get; set; }
        public QuotationStatus Status { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
