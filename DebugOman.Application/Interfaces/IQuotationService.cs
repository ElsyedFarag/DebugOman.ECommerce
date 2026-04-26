using DebugOman.Application.ViewModels.Quotations;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IQuotationService
    {
        // CRUD Operations
        Task<Quotation?> GetQuotationByIdAsync(int id);
        Task<IEnumerable<Quotation>> GetAllQuotationsAsync(DateTime? fromDate = null, DateTime? toDate = null, QuotationStatus? status = null);
        Task<IEnumerable<Quotation>> GetAllQuotationsCanBeConvertedToOrderAsync();
        Task<Quotation> CreateQuotationAsync(Quotation quotation, List<QuotationItem> items);
        Task<Quotation> CreateQuotationFromViewModelAsync(CreateQuotationViewModel viewModel);
        Task UpdateQuotationAsync(Quotation quotation);
        Task<bool> DeleteQuotationAsync(int id);
        Task<bool> SoftDeleteQuotationAsync(int id);

        // Quotation Items
        Task<IEnumerable<QuotationItem>> GetQuotationItemsAsync(int quotationId);
        Task<QuotationItem> AddQuotationItemAsync(int quotationId, QuotationItem item);
        Task<bool> RemoveQuotationItemAsync(int itemId);
        Task<bool> UpdateQuotationItemAsync(QuotationItem item);

        // Status Management
        Task<Quotation> UpdateQuotationStatusAsync(int quotationId, QuotationStatus status, string? note = null);
        Task<Quotation> SendQuotationAsync(int quotationId);
        Task<Quotation> AcceptQuotationAsync(int quotationId);
        Task<Quotation> RejectQuotationAsync(int quotationId, string? reason = null);
        Task<Quotation> ExpireQuotationAsync(int quotationId);

        // Conversion to Order
        Task<Order> ConvertToOrderAsync(int quotationId, int? cashierId = null);

        // Validation & Calculations
        bool IsQuotationValid(Quotation quotation);
        Task<decimal> CalculateQuotationTotalAsync(int quotationId);

        // Statistics & Reports
        Task<QuotationStatistics> GetQuotationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> ExportQuotationsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> GenerateQuotationPdfAsync(int quotationId);

        // History
        Task<IEnumerable<QuotationHistory>> GetQuotationHistoryAsync(int quotationId);
    }

}