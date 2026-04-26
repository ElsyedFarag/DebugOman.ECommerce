using DebugOman.Application.ViewModels.DeliveryNotes;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IDeliveryNoteService
    {
        // Basic CRUD
        Task<DeliveryNote?> GetDeliveryNoteByIdAsync(int id);
        Task<IEnumerable<DeliveryNote>> GetAllDeliveryNotesAsync(DateTime? fromDate = null, DateTime? toDate = null, DeliveryNoteStatus? status = null);
        Task<DeliveryNote> CreateDeliveryNoteAsync(DeliveryNote deliveryNote, List<DeliveryNoteItem> items);
        Task<DeliveryNote> UpdateDeliveryNoteAsync(DeliveryNote deliveryNote);
        Task<bool> DeleteDeliveryNoteAsync(int id);
        Task<bool> SoftDeleteDeliveryNoteAsync(int id, string deletedBy);

        // Business Methods
        Task<DeliveryNote> CreateDeliveryNoteFromQuotationAsync(int quotationId, int preparedById, List<DeliveryNoteItem>? customItems = null);
        Task<DeliveryNote> UpdateDeliveryNoteStatusAsync(int deliveryNoteId, DeliveryNoteStatus status, string? note = null);
        Task<DeliveryNote> ConfirmDeliveryAsync(int deliveryNoteId, string receivedBy);
        Task<IEnumerable<DeliveryNoteItem>> GetDeliveryNoteItemsAsync(int deliveryNoteId);
        Task<bool> CanBeReturnedAsync(int deliveryNoteId);
        Task<Dictionary<int, int>> GetPendingDeliveryQuantitiesAsync(int quotationId);
        Task<bool> IsFullyDeliveredAsync(int deliveryNoteId);

        // Reports & Statistics
        Task<DeliveryNoteStatistics> GetDeliveryNoteStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> ExportDeliveryNotesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
    }
}