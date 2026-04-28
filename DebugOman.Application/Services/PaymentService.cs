using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Payments;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PaymentService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<PaymentDetailsViewModel> GetPaymentDetailsAsync(int id)
        {
            var payment = await _unitOfWork.Repository<Payment>().FirstOrDefaultAsync(
                predicate: p => p.Id == id,
                include: q => q
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Customer)
                    .Include(p => p.PaymentMethod),
                asNoTracking: true);

            if (payment == null)
                throw new Exception($"Payment with ID {id} not found");

            var invoice = payment.Invoice!;

            var invoicePayments = await _unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.InvoiceId == invoice.Id && p.Status == PaymentStatus.Paid,
                include: q => q.Include(p => p.PaymentMethod),
                asNoTracking: true);

            // Get gateway transactions
            var transactions = await _unitOfWork.Repository<PaymentTransaction>().GetAllAsync(
                predicate: t => t.PaymentId == id,
                orderBy: q => q.OrderByDescending(t => t.CreatedAt),
                asNoTracking: true);

            var viewModel = new PaymentDetailsViewModel
            {
                Id = payment.Id,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                Status = payment.Status.ToString(),
                StatusColor = GetStatusColor(payment.Status),

                InvoiceId = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                InvoiceTotalAmount = invoice.TotalAmount,
                InvoicePaidAmount = invoice.PaidAmount,
                InvoiceRemainingAmount = invoice.TotalAmount - invoice.PaidAmount,
                InvoiceStatus = invoice.Status.ToString(),
                CustomerName = invoice.Customer?.FullName ?? "N/A",
                CustomerEmail = invoice.Customer?.Email ?? "N/A",
                CustomerPhone = invoice.Customer?.PhoneNumber ?? "N/A",

                PaymentMethodId = payment.PaymentMethodId,
                PaymentMethodName = payment.PaymentMethod?.Name ?? "N/A",
                PaymentMethodDescription = payment.PaymentMethod?.Description,

                ReferenceNumber = payment.ReferenceNumber,
                TransactionId = payment.TransactionId,
                Notes = payment.Notes,

                CreatedBy = payment.CreatedBy,
                CreatedAt = payment.CreatedAt,
                UpdatedAt = payment.UpdatedAt,

                RefundedFromPaymentId = payment.RefundedFromPaymentId,

                Refunds = invoicePayments
                    .Where(p => p.RefundedFromPaymentId == id)
                    .Select(p => new PaymentRefundViewModel
                    {
                        Id = p.Id,
                        RefundAmount = Math.Abs(p.Amount),
                        RefundDate = p.PaymentDate,
                        Reason = p.Notes,
                        ProcessedBy = p.CreatedBy
                    }).ToList(),

                Transactions = transactions.Select(t => new GatewayTransactionViewModel
                {
                    Id = t.Id,
                    TransactionType = t.TransactionType,
                    GatewayTransactionId = t.GatewayTransactionId,
                    Amount = t.Amount,
                    Status = t.Status,
                    CreatedAt = t.CreatedAt,
                    ErrorMessage = t.ErrorMessage
                }).ToList()
            };

            return viewModel;
        }

        public async Task<PaymentListViewModel> GetFilteredPaymentsAsync(PaymentFilterViewModel filter)
        {
            var query = _unitOfWork.Repository<Payment>()
                .Query()
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Customer)
                    .Include(p => p.PaymentMethod)
                    .AsNoTracking();

            if (filter.FromDate.HasValue)
                query = query.Where(p => p.PaymentDate.Date >= filter.FromDate.Value.Date);

            if (filter.ToDate.HasValue)
                query = query.Where(p => p.PaymentDate.Date <= filter.ToDate.Value.Date);

            if (filter.Status.HasValue)
                query = query.Where(p => p.Status == filter.Status.Value);

            if (filter.PaymentMethodId.HasValue)
                query = query.Where(p => p.PaymentMethodId == filter.PaymentMethodId.Value);

            if (!string.IsNullOrWhiteSpace(filter.InvoiceNumber))
                query = query.Where(p => p.Invoice != null && p.Invoice.InvoiceNumber.Contains(filter.InvoiceNumber));

            if (filter.CustomerId.HasValue)
                query = query.Where(p => p.Invoice != null && p.Invoice.CustomerId == filter.CustomerId.Value);

            var payments = await query
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            var viewModels = payments.Select(p => MapToViewModel(p)).ToList();

            return new PaymentListViewModel
            {
                Payments = viewModels,
                Filter = filter,
                Summary = CalculateSummary(viewModels)
            };
        }

        public async Task<IEnumerable<PaymentViewModel>> GetPaymentsByInvoiceAsync(int invoiceId)
        {
            var payments = await _unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.InvoiceId == invoiceId,
                include: q => q.Include(p => p.PaymentMethod),
                orderBy: q => q.OrderByDescending(p => p.PaymentDate),
                asNoTracking: true);

            var result = new List<PaymentViewModel>();
            foreach (var payment in payments)
            {
                var invoice = await _unitOfWork.Repository<Invoice>().GetByIdAsync(payment.InvoiceId);
                var viewModel = MapToViewModel(payment);
                if (invoice != null)
                {
                    viewModel.InvoiceNumber = invoice.InvoiceNumber;
                }
                result.Add(viewModel);
            }

            return result;
        }

        public async Task<IEnumerable<PaymentViewModel>> GetPaymentsByCustomerAsync(int customerId)
        {
            var invoices = await _unitOfWork.Repository<Invoice>().GetAllAsync(
                predicate: i => i.CustomerId == customerId,
                asNoTracking: true);

            var invoiceIds = invoices.Select(i => i.Id).ToList();

            var payments = await _unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => invoiceIds.Contains(p.InvoiceId),
                include: q => q.Include(p => p.PaymentMethod),
                orderBy: q => q.OrderByDescending(p => p.PaymentDate),
                asNoTracking: true);

            return payments.Select(p => MapToViewModel(p)).ToList();
        }

        public async Task<PaymentViewModel> ProcessPaymentAsync(CreatePaymentViewModel model, string createdBy)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var invoice = await _unitOfWork.Repository<Invoice>().FirstOrDefaultAsync(
                    predicate: i => i.Id == model.InvoiceId,
                    include: q => q.Include(i => i.Customer),
                    asNoTracking: false);

                if (invoice == null)
                    throw new Exception($"Invoice with ID {model.InvoiceId} not found");

                if (invoice.Status == InvoiceStatus.Cancelled)
                    throw new Exception("Cannot process payment for cancelled invoice");

                if (invoice.Status == InvoiceStatus.Paid)
                    throw new Exception("Invoice is already fully paid");

                decimal remainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                if (model.Amount > remainingAmount + 0.001m)
                    throw new Exception($"Payment amount ({model.Amount:F3} OMR) exceeds remaining amount ({remainingAmount:F3} OMR)");

                if (model.Amount <= 0)
                    throw new Exception("Payment amount must be greater than zero");

                var paymentMethod = await _unitOfWork.Repository<PaymentMethod>().GetByIdAsync(model.PaymentMethodId);
                if (paymentMethod == null)
                    throw new Exception("Invalid payment method");

                var payment = new Payment
                {
                    InvoiceId = model.InvoiceId,
                    PaymentMethodId = model.PaymentMethodId,
                    Amount = model.Amount,
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentStatus.Paid,
                    ReferenceNumber = model.ReferenceNumber,
                    TransactionId = model.TransactionId,
                    Notes = model.Notes,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<Payment>().AddAsync(payment);
                await _unitOfWork.SaveChangesAsync();

                var allPayments = await _unitOfWork.Repository<Payment>().GetAllAsync(
                    predicate: p => p.InvoiceId == model.InvoiceId && p.Status == PaymentStatus.Paid,
                    asNoTracking: true);

                invoice.PaidAmount = allPayments.Sum(p => p.Amount);
                invoice.UpdatedAt = DateTime.UtcNow;

                if (invoice.PaidAmount >= invoice.TotalAmount - 0.001m)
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

                _unitOfWork.Repository<Invoice>().Update(invoice);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return await GetPaymentViewModelById(payment.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<PaymentViewModel> ProcessOnlinePaymentAsync(CreatePaymentViewModel model, string createdBy, string? ipAddress = null, string? userAgent = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var payment = await ProcessPaymentAsync(model, createdBy);

                await LogGatewayTransactionAsync(
                    paymentId: payment.Id,
                    transactionType: "Authorize",
                    gatewayTransactionId: model.TransactionId,
                    gatewayResponse: "{\"status\":\"success\",\"message\":\"Payment authorized\"}",
                    amount: model.Amount,
                    status: "Completed",
                    errorMessage: null
                );

                await transaction.CommitAsync();
                return payment;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                await LogGatewayTransactionAsync(
                    paymentId: 0,
                    transactionType: "Authorize",
                    gatewayTransactionId: model.TransactionId,
                    gatewayResponse: $"{{\"status\":\"failed\",\"message\":\"{ex.Message}\"}}",
                    amount: model.Amount,
                    status: "Failed",
                    errorMessage: ex.Message
                );

                throw;
            }
        }

        public async Task<PaymentTransaction> LogGatewayTransactionAsync(
            int paymentId,
            string transactionType,
            string? gatewayTransactionId,
            string? gatewayResponse,
            decimal amount,
            string? status,
            string? errorMessage = null)
        {
            var transaction = new PaymentTransaction
            {
                PaymentId = paymentId,
                TransactionType = transactionType,
                GatewayTransactionId = gatewayTransactionId,
                GatewayResponse = gatewayResponse,
                Amount = amount,
                Status = status,
                ErrorMessage = errorMessage,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<PaymentTransaction>().AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            return transaction;
        }

        public async Task<bool> CapturePaymentAsync(int paymentId, string? ipAddress = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var payment = await GetPaymentById(paymentId);

                if (payment.Status != PaymentStatus.Paid)
                    throw new Exception("Cannot capture a payment that is not successful");

                await LogGatewayTransactionAsync(
                    paymentId: paymentId,
                    transactionType: "Capture",
                    gatewayTransactionId: payment.TransactionId,
                    gatewayResponse: "{\"status\":\"success\",\"message\":\"Payment captured\"}",
                    amount: payment.Amount,
                    status: "Completed",
                    errorMessage: null
                );

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                await LogGatewayTransactionAsync(
                    paymentId: paymentId,
                    transactionType: "Capture",
                    gatewayTransactionId: null,
                    gatewayResponse: $"{{\"status\":\"failed\",\"message\":\"{ex.Message}\"}}",
                    amount: 0,
                    status: "Failed",
                    errorMessage: ex.Message
                );

                throw;
            }
        }

        public async Task<bool> VoidPaymentAsync(int paymentId, string reason, string? ipAddress = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var payment = await GetPaymentById(paymentId);

                if (payment.Status != PaymentStatus.Paid)
                    throw new Exception("Cannot void a payment that is not successful");

                payment.Status = PaymentStatus.Failed;
                payment.Notes = $"Voided: {reason}";
                payment.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Payment>().Update(payment);
                await _unitOfWork.SaveChangesAsync();

                await LogGatewayTransactionAsync(
                    paymentId: paymentId,
                    transactionType: "Void",
                    gatewayTransactionId: payment.TransactionId,
                    gatewayResponse: $"{{\"status\":\"success\",\"message\":\"Payment voided\",\"reason\":\"{reason}\"}}",
                    amount: payment.Amount,
                    status: "Completed",
                    errorMessage: null
                );

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<PaymentTransaction?> GetLastTransactionAsync(int paymentId)
        {
            return await _unitOfWork.Repository<PaymentTransaction>()
                .FirstOrDefaultAsync(
                    predicate: t => t.PaymentId == paymentId,
                    q => q.OrderByDescending(t => t.CreatedAt),
                    asNoTracking: true
                );
        }

        public async Task<PaymentViewModel> ProcessCashPaymentAsync(int invoiceId, decimal amount, string createdBy)
        {
            var cashMethod = await _unitOfWork.Repository<PaymentMethod>().FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "cash",
                asNoTracking: true);

            if (cashMethod == null)
                throw new Exception("Cash payment method not found. Please configure it first.");

            var model = new CreatePaymentViewModel
            {
                InvoiceId = invoiceId,
                PaymentMethodId = cashMethod.Id,
                Amount = amount,
                ReferenceNumber = $"CASH-{DateTime.Now:yyyyMMddHHmmss}"
            };

            return await ProcessPaymentAsync(model, createdBy);
        }

        public async Task<PaymentViewModel> ProcessCardPaymentAsync(int invoiceId, decimal amount, string transactionId, string createdBy)
        {
            var cardMethod = await _unitOfWork.Repository<PaymentMethod>().FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "credit card" || pm.Name.ToLower() == "debit card",
                asNoTracking: true);

            if (cardMethod == null)
                throw new Exception("Card payment method not found. Please configure it first.");

            var model = new CreatePaymentViewModel
            {
                InvoiceId = invoiceId,
                PaymentMethodId = cardMethod.Id,
                Amount = amount,
                TransactionId = transactionId
            };

            return await ProcessPaymentAsync(model, createdBy);
        }

        public async Task<PaymentViewModel> ProcessBankTransferAsync(int invoiceId, decimal amount, string referenceNumber, string createdBy)
        {
            var bankMethod = await _unitOfWork.Repository<PaymentMethod>().FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == "bank transfer",
                asNoTracking: true);

            if (bankMethod == null)
                throw new Exception("Bank transfer payment method not found. Please configure it first.");

            var model = new CreatePaymentViewModel
            {
                InvoiceId = invoiceId,
                PaymentMethodId = bankMethod.Id,
                Amount = amount,
                ReferenceNumber = referenceNumber
            };

            return await ProcessPaymentAsync(model, createdBy);
        }

        public async Task<PaymentViewModel> ProcessRefundAsync(ProcessRefundViewModel model, string processedBy)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var originalPayment = await _unitOfWork.Repository<Payment>().FirstOrDefaultAsync(
                    predicate: p => p.Id == model.PaymentId,
                    include: q => q
                        .Include(p => p.Invoice)
                        .Include(p => p.PaymentMethod),
                    asNoTracking: false);

                if (originalPayment == null)
                    throw new Exception($"Payment with ID {model.PaymentId} not found");

                if (originalPayment.Status == PaymentStatus.Refunded)
                    throw new Exception("Payment has already been refunded");

                if (model.Amount <= 0)
                    throw new Exception("Refund amount must be greater than zero");

                if (model.Amount > Math.Abs(originalPayment.Amount))
                    throw new Exception("Refund amount cannot exceed original payment amount");

                var totalRefunded = await _unitOfWork.Repository<Payment>().GetAllAsync(
                    predicate: p => p.RefundedFromPaymentId == model.PaymentId && p.Status == PaymentStatus.Refunded,
                    asNoTracking: true);

                var totalRefundedAmount = totalRefunded.Sum(p => Math.Abs(p.Amount));
                var availableForRefund = Math.Abs(originalPayment.Amount) - totalRefundedAmount;

                if (model.Amount > availableForRefund + 0.001m)
                    throw new Exception($"Only {availableForRefund:F3} OMR is available for refund");

                var refundPayment = new Payment
                {
                    InvoiceId = originalPayment.InvoiceId,
                    PaymentMethodId = originalPayment.PaymentMethodId,
                    Amount = -model.Amount,
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentStatus.Refunded,
                    ReferenceNumber = $"REF-{originalPayment.ReferenceNumber ?? originalPayment.Id.ToString()}",
                    TransactionId = originalPayment.TransactionId,
                    Notes = model.Reason,
                    RefundedFromPaymentId = model.PaymentId,
                    CreatedBy = processedBy,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<Payment>().AddAsync(refundPayment);
                await _unitOfWork.SaveChangesAsync();

                var totalRefundedAfter = totalRefundedAmount + model.Amount;
                if (totalRefundedAfter >= Math.Abs(originalPayment.Amount) - 0.001m)
                {
                    originalPayment.Status = PaymentStatus.Refunded;
                    originalPayment.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Payment>().Update(originalPayment);
                    await _unitOfWork.SaveChangesAsync();
                }

                var invoice = originalPayment.Invoice;
                var allPayments = await _unitOfWork.Repository<Payment>().GetAllAsync(
                    predicate: p => p.InvoiceId == invoice!.Id && p.Amount > 0 && p.Status == PaymentStatus.Paid,
                    asNoTracking: true);

                invoice.PaidAmount = allPayments.Sum(p => p.Amount);
                invoice.UpdatedAt = DateTime.UtcNow;

                if (invoice.PaidAmount <= 0)
                {
                    invoice.PaymentStatus = PaymentStatus.Pending;
                    invoice.Status = InvoiceStatus.Issued;
                }
                else if (invoice.PaidAmount < invoice.TotalAmount - 0.001m)
                {
                    invoice.PaymentStatus = PaymentStatus.Partial;
                    invoice.Status = InvoiceStatus.PartiallyPaid;
                }

                _unitOfWork.Repository<Invoice>().Update(invoice);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetPaymentViewModelById(refundPayment.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<decimal> GetRemainingAmountAsync(int invoiceId)
        {
            var invoice = await _unitOfWork.Repository<Invoice>().GetByIdAsync(invoiceId);
            if (invoice == null)
                throw new Exception($"Invoice with ID {invoiceId} not found");

            var payments = await GetPaymentsByInvoiceAsync(invoiceId);
            var paidAmount = payments.Where(p => !p.IsRefund).Sum(p => p.Amount);
            return invoice.TotalAmount - paidAmount;
        }

        public async Task<bool> ValidatePaymentAmountAsync(int invoiceId, decimal amount)
        {
            var remainingAmount = await GetRemainingAmountAsync(invoiceId);
            return amount > 0 && amount <= remainingAmount + 0.001m;
        }

        public async Task<CreatePaymentViewModel> GetCreatePaymentViewModelAsync(int? invoiceId = null)
        {
            var invoices = await _unitOfWork.Repository<Invoice>().GetAllAsync(
                predicate: i => i.Status != InvoiceStatus.Cancelled && i.Status != InvoiceStatus.Paid,
                include: q => q.Include(i => i.Customer),
                orderBy: q => q.OrderByDescending(i => i.CreatedAt),
                asNoTracking: true);

            var availableInvoices = invoices.Where(i => (i.TotalAmount - i.PaidAmount) > 0.001m).ToList();

            var paymentMethods = await _unitOfWork.Repository<PaymentMethod>().GetAllAsync(
                predicate: pm => pm.IsActive,
                orderBy: q => q.OrderBy(pm => pm.Name),
                asNoTracking: true);

            var viewModel = new CreatePaymentViewModel
            {
                Invoices = availableInvoices.Select(i => new SelectListItem
                {
                    Value = i.Id.ToString(),
                    Text = $"{i.InvoiceNumber} - {i.Customer?.FullName} (Remaining: {(i.TotalAmount - i.PaidAmount):F3} OMR)"
                }).ToList(),
                PaymentMethods = paymentMethods.Select(pm => new SelectListItem
                {
                    Value = pm.Id.ToString(),
                    Text = pm.Name
                }).ToList()
            };

            if (invoiceId.HasValue && availableInvoices.Any(i => i.Id == invoiceId.Value))
            {
                viewModel.InvoiceId = invoiceId.Value;
                var selectedInvoice = availableInvoices.First(i => i.Id == invoiceId.Value);
                viewModel.InvoiceNumber = selectedInvoice.InvoiceNumber;
                viewModel.InvoiceTotalAmount = selectedInvoice.TotalAmount;
                viewModel.RemainingAmount = selectedInvoice.TotalAmount - selectedInvoice.PaidAmount;
            }

            return viewModel;
        }

        public async Task<ProcessRefundViewModel> GetProcessRefundViewModelAsync(int paymentId)
        {
            var payment = await GetPaymentById(paymentId);

            var refunds = await _unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.RefundedFromPaymentId == paymentId && p.Status == PaymentStatus.Refunded,
                asNoTracking: true);

            var refundedAmount = refunds.Sum(p => Math.Abs(p.Amount));
            var maxRefundable = Math.Abs(payment.Amount) - refundedAmount;

            var invoice = await _unitOfWork.Repository<Invoice>().GetByIdAsync(payment.InvoiceId);

            return new ProcessRefundViewModel
            {
                PaymentId = paymentId,
                OriginalAmount = Math.Abs(payment.Amount),
                MaxRefundableAmount = maxRefundable,
                InvoiceId = payment.InvoiceId,
                InvoiceNumber = invoice?.InvoiceNumber ?? "N/A",
                PaymentMethodName = payment.PaymentMethod?.Name ?? "N/A",
                PaymentDate = payment.PaymentDate,
                ReferenceNumber = payment.ReferenceNumber
            };
        }

        public async Task<PaymentStatisticsViewModel> GetStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await GetFilteredPaymentsAsync(new PaymentFilterViewModel
            {
                FromDate = fromDate,
                ToDate = toDate
            });

            var successfulPayments = payments.Payments.Where(p => p.PaymentStatus == "Paid" && !p.IsRefund).ToList();
            var totalAmount = successfulPayments.Sum(p => p.Amount);

            var statistics = new PaymentStatisticsViewModel
            {
                TotalPayments = totalAmount,
                TotalTransactions = payments.Payments.Count,
                AveragePaymentValue = payments.Payments.Count > 0 ? totalAmount / payments.Payments.Count : 0,
                PaymentMethodsCount = payments.Payments.Select(p => p.PaymentMethodName).Distinct().Count(),
                PaymentsByMethod = successfulPayments
                    .GroupBy(p => p.PaymentMethodName)
                    .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount)),
                PaymentsByStatus = payments.Payments
                    .GroupBy(p => p.PaymentStatus)
                    .ToDictionary(g => g.Key, g => g.Count()),
                DailyPayments = successfulPayments
                    .GroupBy(p => p.PaymentDate.Date)
                    .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount)),
                RecentPayments = payments.Payments
                    .Take(10)
                    .Select(p => new RecentPaymentViewModel
                    {
                        Id = p.Id,
                        InvoiceNumber = p.InvoiceNumber,
                        CustomerName = p.CustomerName,
                        Amount = p.AbsoluteAmount,
                        PaymentDate = p.PaymentDate,
                        PaymentMethod = p.PaymentMethodName,
                        Status = p.PaymentStatus,
                        StatusColor = p.StatusColor
                    }).ToList()
            };

            statistics.MonthlyTrend = successfulPayments
                .GroupBy(p => p.PaymentDate.ToString("yyyy-MM"))
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount))
                .OrderBy(kvp => kvp.Key)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            return statistics;
        }

        public async Task<byte[]> ExportPaymentsToExcelAsync(PaymentFilterViewModel filter)
        {
            var payments = await GetFilteredPaymentsAsync(filter);

            var csv = new StringBuilder();
            csv.AppendLine("Payment ID,Date,Invoice Number,Customer,Amount,Method,Status,Reference,Transaction ID,Notes,Created By,Created At");

            foreach (var payment in payments.Payments)
            {
                csv.AppendLine($"\"{payment.Id}\",\"{payment.PaymentDate:yyyy-MM-dd HH:mm}\",\"{payment.InvoiceNumber}\",\"{payment.CustomerName}\",{payment.Amount:F3},\"{payment.PaymentMethodName}\",\"{payment.PaymentStatus}\",\"{payment.ReferenceNumber}\",\"{payment.TransactionId}\",\"{payment.Notes}\",\"{payment.CreatedBy}\",\"{payment.CreatedAt:yyyy-MM-dd HH:mm}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<decimal> GetInvoiceRemainingAmountAsync(int invoiceId)
        {
            return await GetRemainingAmountAsync(invoiceId);
        }

        public async Task<bool> VerifyPaymentAsync(int paymentId)
        {
            var payment = await GetPaymentById(paymentId);

            if (payment.Status != PaymentStatus.Paid)
                return false;

            var invoice = await _unitOfWork.Repository<Invoice>().GetByIdAsync(payment.InvoiceId);
            var totalPayments = await GetPaymentsByInvoiceAsync(invoice!.Id);
            var totalPaid = totalPayments.Where(p => !p.IsRefund).Sum(p => p.Amount);

            return Math.Abs(invoice.PaidAmount - totalPaid) < 0.001m;
        }

        private async Task<Payment> GetPaymentById(int id)
        {
            var payment = await _unitOfWork.Repository<Payment>().FirstOrDefaultAsync(
                predicate: p => p.Id == id,
                include: q => q
                    .Include(p => p.Invoice)
                        .ThenInclude(i => i!.Customer)
                    .Include(p => p.PaymentMethod),
                asNoTracking: true);

            return payment ?? throw new Exception($"Payment with ID {id} not found");
        }

        private async Task<PaymentViewModel> GetPaymentViewModelById(int id)
        {
            var payment = await GetPaymentById(id);
            return MapToViewModel(payment);
        }

        private PaymentViewModel MapToViewModel(Payment payment)
        {
            return new PaymentViewModel
            {
                Id = payment.Id,
                InvoiceId = payment.InvoiceId,
                InvoiceNumber = payment.Invoice?.InvoiceNumber ?? "N/A",
                CustomerName = payment.Invoice?.Customer?.FullName ?? "N/A",
                PaymentMethodId = payment.PaymentMethodId,
                PaymentMethodName = payment.PaymentMethod?.Name ?? "N/A",
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                PaymentStatus = payment.Status.ToString(),
                StatusColor = GetStatusColor(payment.Status),
                ReferenceNumber = payment.ReferenceNumber,
                TransactionId = payment.TransactionId,
                Notes = payment.Notes,
                CreatedBy = payment.CreatedBy,
                CreatedAt = payment.CreatedAt,
                RefundedFromPaymentId = payment.RefundedFromPaymentId
            };
        }

        private PaymentSummaryViewModel CalculateSummary(List<PaymentViewModel> payments)
        {
            var successful = payments.Where(p => p.PaymentStatus == "Paid" && !p.IsRefund).ToList();

            return new PaymentSummaryViewModel
            {
                TotalAmount = successful.Sum(p => p.Amount),
                TotalCount = payments.Count,
                PaidCount = payments.Count(p => p.PaymentStatus == "Paid" && !p.IsRefund),
                PendingCount = payments.Count(p => p.PaymentStatus == "Pending"),
                FailedCount = payments.Count(p => p.PaymentStatus == "Failed"),
                RefundedCount = payments.Count(p => p.PaymentStatus == "Refunded")
            };
        }

        private string GetStatusColor(PaymentStatus status)
        {
            return status switch
            {
                PaymentStatus.Pending => "warning",
                PaymentStatus.Paid => "success",
                PaymentStatus.Failed => "danger",
                PaymentStatus.Refunded => "info",
                _ => "secondary"
            };
        }
    }
}