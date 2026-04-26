using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class CreditNoteViewModel
    {
        public int Id { get; set; }
        public string CreditNoteNumber { get; set; } = string.Empty;
        public CreditNoteType CreditNoteType { get; set; }
        public string CreditNoteTypeName => CreditNoteType.ToString();
        public int? QuotationId { get; set; }
        public string? QuotationNumber { get; set; }
        public int? DeliveryNoteId { get; set; }
        public string? DeliveryNoteNumber { get; set; }
        public int CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public DateTime CreditNoteDate { get; set; }
        public decimal TotalCreditAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TaxRate { get; set; }
        public string? Reason { get; set; }
        public CreditNoteStatus Status { get; set; }
        public string StatusName => Status.ToString();
        public DateTime? ApprovedAt { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<CreditNoteItemViewModel> Items { get; set; } = new();
    }
}