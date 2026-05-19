using DebugOman.Application.DTOs.Quotations;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IQuotationService
    {
        Task<Quotation> CreateQuotationAsync(CreateQuotationDto dto, int employeeId);
        Task<Quotation?> GetQuotationByIdAsync(int id);
        Task<Quotation?> GetQuotationByNumberAsync(string quotationNumber);
        Task<IEnumerable<Quotation>> GetQuotationsByCustomerAsync(int customerId);
        Task<IEnumerable<Quotation>> GetQuotationsByStatusAsync(QuotationStatus status);
        Task<(IEnumerable<Quotation> Items, int TotalCount)> GetQuotationsPagedAsync(
            int page, int pageSize, QuotationStatus? status = null, string? searchTerm = null);
        Task<Quotation> UpdateQuotationStatusAsync(int id, UpdateQuotationStatusDto dto, int employeeId);
        Task<Quotation> SendQuotationAsync(int id, int employeeId);
        Task<Quotation> AddFollowUpAsync(int id, string notes, int employeeId);
        Task<Order> ConvertToOrderAsync(int quotationId, int employeeId);
        Task<Invoice> ConvertToInvoiceAsync(int quotationId, int employeeId);
        Task<bool> DeleteQuotationAsync(int id);
        Task<bool> ArchiveQuotationAsync(int id);
        Task<IEnumerable<Quotation>> GetExpiringQuotationsAsync(int daysThreshold = 7);
        Task<QuotationStatisticsDto> GetQuotationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
    }
}