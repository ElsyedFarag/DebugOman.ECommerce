// DebugOman.Application/Interfaces/Services/IDeliveryNoteService.cs
using DebugOman.Application.Services;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface ICreditNoteService
    {
        // Basic CRUD
        Task<CreditNote?> GetCreditNoteByIdAsync(int id);
        Task<IEnumerable<CreditNote>> GetAllCreditNotesAsync(DateTime? fromDate = null, DateTime? toDate = null, CreditNoteStatus? status = null, CreditNoteType? type = null);
        Task<CreditNote> CreateCreditNoteAsync(CreditNote creditNote, List<CreditNoteItem> items);
        Task<CreditNote> UpdateCreditNoteAsync(CreditNote creditNote);
        Task<bool> DeleteCreditNoteAsync(int id);
        Task<bool> SoftDeleteCreditNoteAsync(int id, string deletedBy);

        // Business Methods
        Task<CreditNote> CreateReturnFromDeliveryNoteAsync(int deliveryNoteId, string reason, List<CreditNoteItem> items, string createdBy);
        Task<CreditNote> CreateDiscountCreditNoteAsync(int quotationId, decimal discountAmount, string reason, string createdBy);
        Task<CreditNote> ApproveCreditNoteAsync(int id, string approvedBy);
        Task<CreditNote> ApplyCreditNoteAsync(int id);
        Task<CreditNote> RejectCreditNoteAsync(int id, string rejectionReason);
        Task<IEnumerable<CreditNoteItem>> GetCreditNoteItemsAsync(int creditNoteId);
        Task<decimal> GetCustomerTotalCreditNotesAsync(int customerId);
        Task<bool> IsCreditNoteAppliedAsync(int id);
        Task<bool> CanBeReturnedAsync(int deliveryNoteId);

        // Reports & Statistics
        Task<CreditNoteStatistics> GetCreditNoteStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> ExportCreditNotesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
    }
}