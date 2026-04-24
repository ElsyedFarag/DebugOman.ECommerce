// DebugOman.Application/Interfaces/IPaymentService.cs
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IPaymentService
    {
        // Payment CRUD
        Task<Payment> GetPaymentByIdAsync(int id);
        Task<IEnumerable<Payment>> GetAllPaymentsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<Payment>> GetPaymentsByInvoiceAsync(int invoiceId);
        Task<IEnumerable<Payment>> GetPaymentsByCustomerAsync(int customerId);

        // Process Payments
        Task<Payment> ProcessPaymentAsync(int invoiceId, int paymentMethodId, decimal amount,
            string? referenceNumber = null, string? transactionId = null, string? createdBy = null);

        Task<Payment> ProcessCashPaymentAsync(int invoiceId, decimal amount, string? createdBy = null);
        Task<Payment> ProcessCardPaymentAsync(int invoiceId, decimal amount, string? transactionId, string? createdBy = null);
        Task<Payment> ProcessBankTransferAsync(int invoiceId, decimal amount, string? referenceNumber, string? createdBy = null);
        Task<Payment> ProcessMobileWalletAsync(int invoiceId, decimal amount, string? referenceNumber, string? createdBy = null);

        // Refund Payments
        Task<Payment> RefundPaymentAsync(int paymentId, decimal amount, string reason, string? createdBy = null);
        Task<Payment> RefundFullPaymentAsync(int paymentId, string reason, string? createdBy = null);

        // Payment Validation
        Task<bool> ValidatePaymentAmountAsync(int invoiceId, decimal amount);
        Task<decimal> GetRemainingAmountAsync(int invoiceId);

        // Payment Methods
        Task<IEnumerable<PaymentMethod>> GetAllPaymentMethodsAsync();
        Task<PaymentMethod?> GetPaymentMethodByIdAsync(int id);
        Task<PaymentMethod> CreatePaymentMethodAsync(PaymentMethod paymentMethod);
        Task<PaymentMethod> UpdatePaymentMethodAsync(PaymentMethod paymentMethod);
        Task<bool> DeletePaymentMethodAsync(int id);

        // Reports & Statistics
        Task<decimal> GetTotalPaymentsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetPaymentsByMethodAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetPaymentsStatusSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<byte[]> ExportPaymentsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);

        // Payment Gateway Integration (for future use)
        Task<PaymentTransaction> LogGatewayTransactionAsync(int paymentId, string transactionType,
            string? gatewayTransactionId, string? gatewayResponse, decimal amount, string? status);

        Task<bool> VerifyPaymentAsync(int paymentId);
    }
}