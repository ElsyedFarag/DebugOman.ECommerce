using DebugOman.Application.ViewModels.Quotations;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IQuotationService
    {
        Task<Quotation?> GetQuotationByIdAsync(int id);
        Task<IEnumerable<QuotationViewModel>> GetAllQuotationsAsync(DateTime? fromDate = null, DateTime? toDate = null, QuotationStatus? status = null);
        Task<Quotation> CreateQuotationAsync(CreateQuotationViewModel createQuotationViewModel);
        Task UpdateQuotationAsync(Quotation quotation);
        Task<bool> DeleteQuotationAsync(int id);
        Task<bool> SoftDeleteQuotationAsync(int id);
        Task<Quotation> UpdateQuotationStatusAsync(int quotationId, QuotationStatus status, string? note = null);
        Task<Quotation> SendQuotationAsync(int quotationId);
        Task<Quotation> AcceptQuotationAsync(int quotationId);
        Task<Quotation> RejectQuotationAsync(int quotationId, string? reason = null);
        Task<Quotation> ExpireQuotationAsync(int quotationId);
        Task<Order> ConvertToOrderAsync(int quotationId, int? cashierId = null);
        bool IsQuotationValid(Quotation quotation);
        Task<decimal> CalculateQuotationTotalAsync(int quotationId);
        Task<IEnumerable<QuotationHistory>> GetQuotationHistoryAsync(int quotationId);
        Task<QuotationStatistics> GetQuotationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> ExportQuotationsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> GenerateQuotationPdfAsync(int quotationId);
        Task<IEnumerable<Quotation>> GetAllQuotationsCanBeConvertedToOrderAsync();
    }
}