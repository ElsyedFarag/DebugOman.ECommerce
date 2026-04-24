// DebugOman.Application/Services/PaymentService.cs
using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IRepository<Payment> _paymentRepository;
        private readonly IRepository<PaymentMethod> _paymentMethodRepository;
        private readonly IRepository<PaymentTransaction> _paymentTransactionRepository;
        private readonly IRepository<Invoice> _invoiceRepository;
        private readonly IRepository<InvoiceItem> _invoiceItemRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(
            IRepository<Payment> paymentRepository,
            IRepository<PaymentMethod> paymentMethodRepository,
            IRepository<PaymentTransaction> paymentTransactionRepository,
            IRepository<Invoice> invoiceRepository,
            IRepository<InvoiceItem> invoiceItemRepository,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService,
            ILogger<PaymentService> logger)
        {
            _paymentRepository = paymentRepository;
            _paymentMethodRepository = paymentMethodRepository;
            _paymentTransactionRepository = paymentTransactionRepository;
            _invoiceRepository = invoiceRepository;
            _invoiceItemRepository = invoiceItemRepository;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
            _logger = logger;
        }

        // ========================
        // Payment CRUD Operations
        // ========================

        public async Task<Payment> GetPaymentByIdAsync(int id)
        {
            var payment = await _paymentRepository.FirstOrDefaultAsync(
                predicate: p => p.Id == id,
                include: q => q
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i.Customer)
                    .Include(p => p.PaymentMethod),
                asNoTracking: true);

            return payment ?? throw new Exception($"Payment with ID {id} not found");
        }

        public async Task<IEnumerable<Payment>> GetAllPaymentsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await _paymentRepository.GetAllAsync(
                predicate: p => p.Status != PaymentTransactionStatus.Refunded,
                include: q => q
                    .Include(p => p.Invoice)
                    .Include(p => p.PaymentMethod),
                orderBy: q => q.OrderByDescending(p => p.PaymentDate),
                asNoTracking: true);

            var query = payments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.PaymentDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(p => p.PaymentDate.Date <= toDate.Value.Date);

            return query.ToList();
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByInvoiceAsync(int invoiceId)
        {
            return await _paymentRepository.GetAllAsync(
                predicate: p => p.InvoiceId == invoiceId && p.Status != PaymentTransactionStatus.Refunded,
                include: q => q.Include(p => p.PaymentMethod),
                orderBy: q => q.OrderByDescending(p => p.PaymentDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByCustomerAsync(int customerId)
        {
            return await _paymentRepository.GetAllAsync(
                predicate: p => p.Invoice.CustomerId == customerId && p.Status != PaymentTransactionStatus.Refunded,
                include: q => q
                    .Include(p => p.Invoice)
                    .Include(p => p.PaymentMethod),
                orderBy: q => q.OrderByDescending(p => p.PaymentDate),
                asNoTracking: true);
        }

        // ========================
        // Process Payments
        // ========================

        public async Task<Payment> ProcessPaymentAsync(int invoiceId, int paymentMethodId, decimal amount,
            string? referenceNumber = null, string? transactionId = null, string? createdBy = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                // Validate invoice
                var invoice = await _invoiceRepository.FirstOrDefaultAsync(
                    predicate: i => i.Id == invoiceId,
                    include: q => q.Include(i => i.Customer),
                    asNoTracking: false);

                if (invoice == null)
                    throw new Exception($"Invoice with ID {invoiceId} not found");

                if (invoice.Status == InvoiceStatus.Cancelled)
                    throw new Exception("Cannot process payment for cancelled invoice");

                if (invoice.Status == InvoiceStatus.Paid)
                    throw new Exception("Invoice is already fully paid");

                // Validate amount
                decimal remainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                if (amount > remainingAmount)
                    throw new Exception($"Payment amount ({amount:F3} OMR) exceeds remaining amount ({remainingAmount:F3} OMR)");

                if (amount <= 0)
                    throw new Exception("Payment amount must be greater than zero");

                // Validate payment method
                var paymentMethod = await _paymentMethodRepository.GetByIdAsync(paymentMethodId);
                if (paymentMethod == null)
                    throw new Exception("Invalid payment method");

                // Create payment record
                var payment = new Payment
                {
                    InvoiceId = invoiceId,
                    PaymentMethodId = paymentMethodId,
                    Amount = amount,
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentTransactionStatus.Success,
                    ReferenceNumber = referenceNumber,
                    TransactionId = transactionId,
                    CreatedBy = createdBy ?? "System",
                    CreatedAt = DateTime.UtcNow
                };

                await _paymentRepository.AddAsync(payment);
                await _unitOfWork.SaveChangesAsync();

                // Update invoice paid amount
                invoice.PaidAmount = (await GetPaymentsByInvoiceAsync(invoiceId)).Sum(p => p.Amount);
                invoice.UpdatedAt = DateTime.UtcNow;

                // Update invoice status based on payment
                if (invoice.PaidAmount >= invoice.TotalAmount)
                {
                    invoice.PaymentStatus = PaymentStatus.Paid;
                    invoice.Status = InvoiceStatus.Paid;
                    invoice.PaidAt = DateTime.UtcNow;
                }
                else if (invoice.PaidAmount > 0)
                {
                    invoice.PaymentStatus = PaymentStatus.Partial;
                    if (invoice.Status == InvoiceStatus.Draft || invoice.Status == InvoiceStatus.Issued)
                    {
                        invoice.Status = InvoiceStatus.PartiallyPaid;
                    }
                }

                _invoiceRepository.Update(invoice);
                await _unitOfWork.SaveChangesAsync();

                // Log audit
                await _auditLogService.LogAsync(createdBy ?? "System", "System", "ProcessPayment",
                    "Invoice", invoiceId.ToString(),
                    $"Payment of {amount:F3} OMR processed via {paymentMethod.Name}. Invoice: {invoice.InvoiceNumber}",
                    null, null, "PaymentService", "ProcessPaymentAsync", true, null);

                await transaction.CommitAsync();

                return payment;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error processing payment for invoice {InvoiceId}", invoiceId);
                throw;
            }
        }

        public async Task<Payment> ProcessCashPaymentAsync(int invoiceId, decimal amount, string? createdBy = null)
        {
            var cashMethod = await _paymentMethodRepository.FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "cash");

            if (cashMethod == null)
                throw new Exception("Cash payment method not found. Please configure it first.");

            return await ProcessPaymentAsync(invoiceId, cashMethod.Id, amount,
                $"CASH-{DateTime.Now:yyyyMMddHHmmss}", null, createdBy);
        }

        public async Task<Payment> ProcessCardPaymentAsync(int invoiceId, decimal amount, string? transactionId, string? createdBy = null)
        {
            var cardMethod = await _paymentMethodRepository.FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "credit card" || pm.Name.ToLower() == "debit card");

            if (cardMethod == null)
                throw new Exception("Card payment method not found. Please configure it first.");

            return await ProcessPaymentAsync(invoiceId, cardMethod.Id, amount, null, transactionId, createdBy);
        }

        public async Task<Payment> ProcessBankTransferAsync(int invoiceId, decimal amount, string? referenceNumber, string? createdBy = null)
        {
            var bankMethod = await _paymentMethodRepository.FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "bank transfer");

            if (bankMethod == null)
                throw new Exception("Bank transfer payment method not found. Please configure it first.");

            return await ProcessPaymentAsync(invoiceId, bankMethod.Id, amount, referenceNumber, null, createdBy);
        }

        public async Task<Payment> ProcessMobileWalletAsync(int invoiceId, decimal amount, string? referenceNumber, string? createdBy = null)
        {
            var walletMethod = await _paymentMethodRepository.FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "mobile wallet");

            if (walletMethod == null)
                throw new Exception("Mobile wallet payment method not found. Please configure it first.");

            return await ProcessPaymentAsync(invoiceId, walletMethod.Id, amount, referenceNumber, null, createdBy);
        }

        // ========================
        // Refund Payments
        // ========================

        public async Task<Payment> RefundPaymentAsync(int paymentId, decimal amount, string reason, string? createdBy = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var originalPayment = await _paymentRepository.FirstOrDefaultAsync(
                    predicate: p => p.Id == paymentId,
                    include: q => q.Include(p => p.Invoice).Include(p => p.PaymentMethod),
                    asNoTracking: false);

                if (originalPayment == null)
                    throw new Exception($"Payment with ID {paymentId} not found");

                if (originalPayment.Status == PaymentTransactionStatus.Refunded)
                    throw new Exception("Payment has already been refunded");

                if (amount <= 0)
                    throw new Exception("Refund amount must be greater than zero");

                if (amount > originalPayment.Amount)
                    throw new Exception("Refund amount cannot exceed original payment amount");

                // Calculate total refunded amount for this payment
                var totalRefunded = await _paymentRepository.GetAllAsync(
                    predicate: p => p.RefundedFromPaymentId == paymentId && p.Status == PaymentTransactionStatus.Refunded,
                    asNoTracking: true);

                var totalRefundedAmount = totalRefunded.Sum(p => p.Amount);
                var availableForRefund = originalPayment.Amount - totalRefundedAmount;

                if (amount > availableForRefund)
                    throw new Exception($"Only {availableForRefund:F3} OMR is available for refund");

                // Create refund payment record
                var refundPayment = new Payment
                {
                    InvoiceId = originalPayment.InvoiceId,
                    PaymentMethodId = originalPayment.PaymentMethodId,
                    Amount = -amount, // Negative amount for refund
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentTransactionStatus.Refunded,
                    ReferenceNumber = $"REF-{originalPayment.ReferenceNumber ?? originalPayment.Id.ToString()}",
                    TransactionId = originalPayment.TransactionId,
                    Notes = reason,
                    RefundedFromPaymentId = paymentId,
                    CreatedBy = createdBy ?? "System",
                    CreatedAt = DateTime.UtcNow
                };

                await _paymentRepository.AddAsync(refundPayment);
                await _unitOfWork.SaveChangesAsync();

                // Update original payment status if fully refunded
                var totalRefundedAfter = totalRefundedAmount + amount;
                if (totalRefundedAfter >= originalPayment.Amount)
                {
                    originalPayment.Status = PaymentTransactionStatus.Refunded;
                    originalPayment.UpdatedAt = DateTime.UtcNow;
                    _paymentRepository.Update(originalPayment);
                    await _unitOfWork.SaveChangesAsync();
                }

                // Update invoice paid amount
                var invoice = originalPayment.Invoice;
                var allPayments = await GetPaymentsByInvoiceAsync(invoice.Id);
                invoice.PaidAmount = allPayments.Where(p => p.Amount > 0).Sum(p => p.Amount);
                invoice.UpdatedAt = DateTime.UtcNow;

                if (invoice.PaidAmount <= 0)
                {
                    invoice.PaymentStatus = PaymentStatus.Pending;
                    invoice.Status = InvoiceStatus.Issued;
                }
                else if (invoice.PaidAmount < invoice.TotalAmount)
                {
                    invoice.PaymentStatus = PaymentStatus.Partial;
                    invoice.Status = InvoiceStatus.PartiallyPaid;
                }

                _invoiceRepository.Update(invoice);
                await _unitOfWork.SaveChangesAsync();

                // Log audit
                await _auditLogService.LogAsync(createdBy ?? "System", "System", "RefundPayment",
                    "Payment", paymentId.ToString(),
                    $"Refund of {amount:F3} OMR processed. Reason: {reason}",
                    null, null, "PaymentService", "RefundPaymentAsync", true, null);

                await transaction.CommitAsync();

                return refundPayment;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error processing refund for payment {PaymentId}", paymentId);
                throw;
            }
        }

        public async Task<Payment> RefundFullPaymentAsync(int paymentId, string reason, string? createdBy = null)
        {
            var payment = await GetPaymentByIdAsync(paymentId);
            return await RefundPaymentAsync(paymentId, Math.Abs(payment.Amount), reason, createdBy);
        }

        // ========================
        // Payment Validation
        // ========================

        public async Task<bool> ValidatePaymentAmountAsync(int invoiceId, decimal amount)
        {
            var remainingAmount = await GetRemainingAmountAsync(invoiceId);
            return amount > 0 && amount <= remainingAmount;
        }

        public async Task<decimal> GetRemainingAmountAsync(int invoiceId)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
            if (invoice == null)
                throw new Exception($"Invoice with ID {invoiceId} not found");

            var payments = await GetPaymentsByInvoiceAsync(invoiceId);
            var paidAmount = payments.Sum(p => p.Amount);
            return invoice.TotalAmount - paidAmount;
        }

        // ========================
        // Payment Methods Management
        // ========================

        public async Task<IEnumerable<PaymentMethod>> GetAllPaymentMethodsAsync()
        {
            return await _paymentMethodRepository.GetAllAsync(
                predicate: pm => pm.IsActive,
                orderBy: q => q.OrderBy(pm => pm.DisplayOrder),
                asNoTracking: true);
        }

        public async Task<PaymentMethod?> GetPaymentMethodByIdAsync(int id)
        {
            return await _paymentMethodRepository.GetByIdAsync(id);
        }

        public async Task<PaymentMethod> CreatePaymentMethodAsync(PaymentMethod paymentMethod)
        {
            var existing = await _paymentMethodRepository.FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == paymentMethod.Name.ToLower(),
                asNoTracking: true);

            if (existing != null)
                throw new Exception($"Payment method '{paymentMethod.Name}' already exists");

            paymentMethod.CreatedAt = DateTime.UtcNow;
            await _paymentMethodRepository.AddAsync(paymentMethod);
            await _unitOfWork.SaveChangesAsync();

            return paymentMethod;
        }

        public async Task<PaymentMethod> UpdatePaymentMethodAsync(PaymentMethod paymentMethod)
        {
            var existing = await _paymentMethodRepository.GetByIdAsync(paymentMethod.Id);
            if (existing == null)
                throw new Exception("Payment method not found");

            existing.Name = paymentMethod.Name;
            existing.Description = paymentMethod.Description;
            existing.IsActive = paymentMethod.IsActive;
            existing.Gateway = paymentMethod.Gateway;
            existing.DisplayOrder = paymentMethod.DisplayOrder;

            _paymentMethodRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return existing;
        }

        public async Task<bool> DeletePaymentMethodAsync(int id)
        {
            var paymentMethod = await _paymentMethodRepository.GetByIdAsync(id);
            if (paymentMethod == null)
                return false;

            // Check if payment method has any payments
            var hasPayments = await _paymentRepository.FirstOrDefaultAsync(
                predicate: p => p.PaymentMethodId == id,
                asNoTracking: true);

            if (hasPayments != null)
                throw new Exception("Cannot delete payment method with existing payments");

            _paymentMethodRepository.Delete(paymentMethod);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        // ========================
        // Reports & Statistics
        // ========================

        public async Task<decimal> GetTotalPaymentsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await GetAllPaymentsAsync(fromDate, toDate);
            return payments.Where(p => p.Status == PaymentTransactionStatus.Success && p.Amount > 0)
                          .Sum(p => p.Amount);
        }

        public async Task<Dictionary<string, decimal>> GetPaymentsByMethodAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await GetAllPaymentsAsync(fromDate, toDate);

            return payments
                .Where(p => p.Status == PaymentTransactionStatus.Success && p.Amount > 0)
                .GroupBy(p => p.PaymentMethod?.Name ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        }

        public async Task<Dictionary<string, int>> GetPaymentsStatusSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await GetAllPaymentsAsync(fromDate, toDate);

            return payments
                .GroupBy(p => p.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<byte[]> ExportPaymentsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await GetAllPaymentsAsync(fromDate, toDate);

            var csv = new StringBuilder();
            csv.AppendLine("Payment ID,Date,Invoice Number,Amount,Method,Status,Reference,Transaction ID,Created By");

            foreach (var payment in payments)
            {
                csv.AppendLine($"\"{payment.Id}\",\"{payment.PaymentDate:yyyy-MM-dd HH:mm}\",\"{payment.Invoice?.InvoiceNumber ?? "N/A"}\",{payment.Amount:F3},\"{payment.PaymentMethod?.Name ?? "N/A"}\",\"{payment.Status}\",\"{payment.ReferenceNumber}\",\"{payment.TransactionId}\",\"{payment.CreatedBy}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        // ========================
        // Payment Gateway Integration
        // ========================

        public async Task<PaymentTransaction> LogGatewayTransactionAsync(int paymentId, string transactionType,
            string? gatewayTransactionId, string? gatewayResponse, decimal amount, string? status)
        {
            var transaction = new PaymentTransaction
            {
                PaymentId = paymentId,
                TransactionType = transactionType,
                GatewayTransactionId = gatewayTransactionId,
                GatewayResponse = gatewayResponse,
                Amount = amount,
                Status = status,
                CreatedAt = DateTime.UtcNow
            };

            await _paymentTransactionRepository.AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            return transaction;
        }

        public async Task<bool> VerifyPaymentAsync(int paymentId)
        {
            var payment = await GetPaymentByIdAsync(paymentId);

            if (payment.Status != PaymentTransactionStatus.Success)
                return false;

            // Verify that the payment amount is correctly reflected in the invoice
            var invoice = payment.Invoice;
            var totalPayments = await GetPaymentsByInvoiceAsync(invoice.Id);
            var totalPaid = totalPayments.Where(p => p.Status == PaymentTransactionStatus.Success && p.Amount > 0)
                                         .Sum(p => p.Amount);

            return Math.Abs(invoice.PaidAmount - totalPaid) < 0.001m;
        }
    }
}