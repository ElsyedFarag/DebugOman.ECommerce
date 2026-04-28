// DebugOman.Application/Interfaces/IPaymentService.cs
using DebugOman.Application.ViewModels.Payments;
using DebugOman.Domain.Entities;

public interface IPaymentService
{
    // Query Operations
    Task<PaymentDetailsViewModel> GetPaymentDetailsAsync(int id);
    Task<PaymentListViewModel> GetFilteredPaymentsAsync(PaymentFilterViewModel filter);
    Task<IEnumerable<PaymentViewModel>> GetPaymentsByInvoiceAsync(int invoiceId);
    Task<IEnumerable<PaymentViewModel>> GetPaymentsByCustomerAsync(int customerId);

    // Payment Processing
    Task<PaymentViewModel> ProcessPaymentAsync(CreatePaymentViewModel model, string createdBy);
    Task<PaymentViewModel> ProcessCashPaymentAsync(int invoiceId, decimal amount, string createdBy);
    Task<PaymentViewModel> ProcessCardPaymentAsync(int invoiceId, decimal amount, string transactionId, string createdBy);
    Task<PaymentViewModel> ProcessBankTransferAsync(int invoiceId, decimal amount, string referenceNumber, string createdBy);

    // Gateway Integration Methods
    Task<PaymentViewModel> ProcessOnlinePaymentAsync(CreatePaymentViewModel model, string createdBy, string? ipAddress = null, string? userAgent = null);
    Task<PaymentTransaction> LogGatewayTransactionAsync(int paymentId, string transactionType, string? gatewayTransactionId, string? gatewayResponse, decimal amount, string? status, string? errorMessage = null);
    Task<bool> CapturePaymentAsync(int paymentId, string? ipAddress = null);
    Task<bool> VoidPaymentAsync(int paymentId, string reason, string? ipAddress = null);
    Task<PaymentTransaction?> GetLastTransactionAsync(int paymentId);

    // Refund Operations
    Task<PaymentViewModel> ProcessRefundAsync(ProcessRefundViewModel model, string processedBy);

    // Validation
    Task<decimal> GetRemainingAmountAsync(int invoiceId);
    Task<bool> ValidatePaymentAmountAsync(int invoiceId, decimal amount);
    Task<CreatePaymentViewModel> GetCreatePaymentViewModelAsync(int? invoiceId = null);
    Task<ProcessRefundViewModel> GetProcessRefundViewModelAsync(int paymentId);

    // Statistics & Reports
    Task<PaymentStatisticsViewModel> GetStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task<byte[]> ExportPaymentsToExcelAsync(PaymentFilterViewModel filter);

    // AJAX Helpers
    Task<decimal> GetInvoiceRemainingAmountAsync(int invoiceId);
    Task<bool> VerifyPaymentAsync(int paymentId);
}