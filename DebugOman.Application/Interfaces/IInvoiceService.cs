using DebugOman.Application.ViewModels.Invoices;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IInvoiceService
    {
        // Invoice CRUD
        Task<InvoiceDetailsViewModel?> GetInvoiceByIdAsync(int id);
        Task<InvoiceDetailsViewModel?> GetInvoiceByOrderIdAsync(int orderId);
        Task<IEnumerable<Invoice>> GetAllInvoicesAsync(DateTime? fromDate = null, DateTime? toDate = null, InvoiceStatus? status = null);
        Task<InvoiceDetailsViewModel> CreateInvoiceFromOrderAsync(int orderId);
        Task<InvoiceDetailsViewModel> CreateInvoiceAsync(CreateInvoiceViewModel model);
        Task<InvoiceDetailsViewModel> GetInvoiceDetailsAsync(int id);
        Task<string> GenerateInvoiceNumberAsync();
        Task<InvoiceDetailsViewModel> UpdateInvoiceStatusAsync(int invoiceId, InvoiceStatus status);
        Task<bool> CancelInvoiceAsync(int id, string reason);
        Task<bool> DeleteInvoiceAsync(int id);

        // Invoice Items
        Task<InvoiceItem> AddInvoiceItemAsync(InvoiceItem item);
        Task<InvoiceItem> UpdateInvoiceItemAsync(InvoiceItem item);
        Task<bool> RemoveInvoiceItemAsync(int itemId);
        Task<IEnumerable<InvoiceItem>> GetInvoiceItemsAsync(int invoiceId);

        // Payments
        Task<Payment> AddPaymentAsync(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber = null, string? createdBy = null);

        // Reports & Statistics
        Task<byte[]> ExportInvoicesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetPaymentMethodSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetTotalRevenueAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetOutstandingAmountAsync();
        Task<Dictionary<string, int>> GetInvoiceStatusStatisticsAsync();
        Task<Dictionary<string, decimal>> GetDailyRevenueAsync(int days = 30);
        Task<Dictionary<string, int>> GetMonthlyRevenueAsync(int year);

        // Filter
        Task<IEnumerable<Invoice>> GetFilteredInvoicesAsync(InvoiceFilterViewModel filter);
    }
}