// DebugOman.Application/Services/DeliveryNoteService.cs
namespace DebugOman.Application.Services
{
    public class CreditNoteStatistics
    {
        public int TotalCreditNotes { get; set; }
        public decimal TotalCreditAmount { get; set; }

        public int PendingCount { get; set; }
        public int ApprovedCount { get; set; }
        public int AppliedCount { get; set; }
        public int RejectedCount { get; set; }
        public int CancelledCount { get; set; }

        public decimal ReturnCreditAmount { get; set; }
        public decimal DiscountCreditAmount { get; set; }
        public decimal WriteOffCreditAmount { get; set; }

        public int ReturnCount { get; set; }
        public int DiscountCount { get; set; }
        public int WriteOffCount { get; set; }

        public double ApprovalRate { get; set; }
        public double ApplicationRate { get; set; }
    }
}