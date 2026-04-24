using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IInvoiceService
    {
        // Invoice CRUD
        Task<Invoice> GetInvoiceByIdAsync(int id);
        Task<IEnumerable<Invoice>> GetAllInvoicesAsync(DateTime? fromDate = null, DateTime? toDate = null, InvoiceStatus? status = null);
        Task<Invoice> CreateInvoiceFromOrderAsync(int orderId, int? cashierId = null);
        Task<Invoice> CreateInvoiceDirectlyAsync(Invoice invoice, List<InvoiceItem> items);
        Task<Invoice> UpdateInvoiceAsync(Invoice invoice);
        Task<Invoice> UpdateInvoiceStatusAsync(int invoiceId, InvoiceStatus status);
        Task<bool> CancelInvoiceAsync(int id, string reason);
        Task<bool> DeleteInvoiceAsync(int id);

        // Invoice Items
        Task<InvoiceItem> AddInvoiceItemAsync(InvoiceItem item);
        Task<InvoiceItem> UpdateInvoiceItemAsync(InvoiceItem item);
        Task<bool> RemoveInvoiceItemAsync(int itemId);
        Task<IEnumerable<InvoiceItem>> GetInvoiceItemsAsync(int invoiceId);

        // Payments
        Task<Payment> AddPaymentAsync(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber = null, string? createdBy = null);
        Task<Payment> ProcessPaymentAsync(int invoiceId, decimal amount, int paymentMethodId, string? referenceNumber = null);
        Task<bool> RefundPaymentAsync(int paymentId, decimal amount, string reason);
        Task<IEnumerable<Payment>> GetInvoicePaymentsAsync(int invoiceId);

        // Reports & Statistics
        Task<byte[]> ExportInvoicesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetPaymentMethodSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetTotalRevenueAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetOutstandingAmountAsync();
        Task<Dictionary<string, int>> GetInvoiceStatusStatisticsAsync();
        Task<Dictionary<string, decimal>> GetDailyRevenueAsync(int days = 30);
        Task<Dictionary<string, int>> GetMonthlyRevenueAsync(int year);
    }
}