// DebugOman.Application/Services/InvoiceService.cs
using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly IRepository<Invoice> _invoiceRepository;
        private readonly IRepository<InvoiceItem> _invoiceItemRepository;
        private readonly IRepository<Payment> _paymentRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;
        private readonly IPaymentService _paymentService;
        public InvoiceService(
            IRepository<Invoice> invoiceRepository,
            IRepository<InvoiceItem> invoiceItemRepository,
            IRepository<Payment> paymentRepository,
            IRepository<Order> orderRepository,
            IRepository<Product> productRepository,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService,
            IPaymentService paymentService)
        {
            _invoiceRepository = invoiceRepository;
            _invoiceItemRepository = invoiceItemRepository;
            _paymentRepository = paymentRepository;
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
            _paymentService = paymentService;
        }


        // ========================
        // Invoice CRUD
        // ========================

        public async Task<Invoice> GetInvoiceByIdAsync(int id)
        {
            var invoice = await _invoiceRepository.FirstOrDefaultAsync(
                predicate: i => i.Id == id,
                include: q => q
                    .Include(i => i.Customer)
                    .Include(i => i.Cashier)
                    .Include(i => i.Order)
                    .Include(i => i.InvoiceItems)
                        .ThenInclude(ii => ii.Product)
                    .Include(i => i.Payments),
                asNoTracking: true);

            return invoice ?? new Invoice();
        }

        public async Task<IEnumerable<Invoice>> GetAllInvoicesAsync(DateTime? fromDate = null, DateTime? toDate = null, InvoiceStatus? status = null)
        {
            var invoices = await _invoiceRepository.GetAllAsync(
                predicate: i => true,
                include: q => q
                    .Include(i => i.Customer)
                    .Include(i => i.Cashier)
                    .Include(i => i.Payments),
                orderBy: q => q.OrderByDescending(i => i.InvoiceDate),
                asNoTracking: true);

            var query = invoices.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(i => i.InvoiceDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(i => i.InvoiceDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                query = query.Where(i => i.Status == status.Value);

            return query.ToList();
        }

        public async Task<Invoice> CreateInvoiceFromOrderAsync(int orderId, int? cashierId = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await _orderRepository.FirstOrDefaultAsync(
                    predicate: o => o.Id == orderId,
                    include: q => q
                        .Include(o => o.Customer)
                        .Include(o => o.Cashier)
                        .Include(o => o.OrderLines)
                            .ThenInclude(ol => ol.Product),
                    asNoTracking: true);

                if (order == null)
                    throw new Exception($"Order with ID {orderId} not found");

                // Check if invoice already exists
                var existingInvoice = await _invoiceRepository.FirstOrDefaultAsync(
                    predicate: i => i.OrderId == orderId,
                    asNoTracking: true);

                if (existingInvoice != null && existingInvoice.Id > 0)
                    throw new Exception("Invoice already exists for this order");

                var invoice = new Invoice
                {
                    InvoiceNumber = await GenerateInvoiceNumberAsync(),
                    OrderId = orderId,
                    CustomerId = order.CustomerId,
                    CashierId = cashierId ?? order.CashierId,
                    InvoiceDate = DateTime.UtcNow,
                    Status = InvoiceStatus.Issued,
                    PaymentStatus = PaymentStatus.Pending,
                    SubTotal = order.SubTotal,
                    Discount = order.Discount,
                    Tax = order.Tax,
                    ShippingCost = order.ShippingCost,
                    TotalAmount = order.TotalAmount,
                    PaidAmount = 0,
                    Notes = order.Notes,
                    CreatedAt = DateTime.UtcNow
                };

                await _invoiceRepository.AddAsync(invoice);
                await _unitOfWork.SaveChangesAsync();

                // Create invoice items
                foreach (var orderItem in order.OrderLines)
                {
                    var invoiceItem = new InvoiceItem
                    {
                        InvoiceId = invoice.Id,
                        ProductId = orderItem.ProductId,
                        ProductNameSnapshot = orderItem.ProductNameSnapshot ?? orderItem.Product?.Name ?? "Unknown Product",
                        Quantity = orderItem.Quantity,
                        UnitPrice = orderItem.UnitPrice,
                        TotalPrice = orderItem.TotalPrice
                    };
                    await _invoiceItemRepository.AddAsync(invoiceItem);
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return invoice;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Invoice> CreateInvoiceDirectlyAsync(Invoice invoice, List<InvoiceItem> items)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                invoice.InvoiceNumber = await GenerateInvoiceNumberAsync();
                invoice.InvoiceDate = DateTime.UtcNow;
                invoice.CreatedAt = DateTime.UtcNow;
                invoice.Status = InvoiceStatus.Draft;
                invoice.PaymentStatus = PaymentStatus.Pending;
                invoice.PaidAmount = 0;

                // Calculate totals
                invoice.SubTotal = items.Sum(i => i.TotalPrice);
                invoice.TotalAmount = invoice.SubTotal - invoice.Discount + invoice.Tax + invoice.ShippingCost;

                await _invoiceRepository.AddAsync(invoice);
                await _unitOfWork.SaveChangesAsync();

                foreach (var item in items)
                {
                    item.InvoiceId = invoice.Id;
                    await _invoiceItemRepository.AddAsync(item);
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return invoice;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Invoice> UpdateInvoiceAsync(Invoice invoice)
        {
            var existing = await _invoiceRepository.GetByIdAsync(invoice.Id);
            if (existing == null)
                throw new Exception("Invoice not found");

            existing.CustomerId = invoice.CustomerId;
            existing.Status = invoice.Status;
            existing.Notes = invoice.Notes;
            existing.Discount = invoice.Discount;
            existing.Tax = invoice.Tax;
            existing.ShippingCost = invoice.ShippingCost;
            existing.UpdatedAt = DateTime.UtcNow;

            // Recalculate total
            var items = await GetInvoiceItemsAsync(invoice.Id);
            existing.SubTotal = items.Sum(i => i.TotalPrice);
            existing.TotalAmount = existing.SubTotal - existing.Discount + existing.Tax + existing.ShippingCost;

            _invoiceRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return existing;
        }

        public async Task<Invoice> UpdateInvoiceStatusAsync(int invoiceId, InvoiceStatus status)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
            if (invoice == null)
                throw new Exception("Invoice not found");

            invoice.Status = status;
            invoice.UpdatedAt = DateTime.UtcNow;

            if (status == InvoiceStatus.Paid)
            {
                invoice.PaidAt = DateTime.UtcNow;
                invoice.PaymentStatus = PaymentStatus.Paid;
            }

            _invoiceRepository.Update(invoice);
            await _unitOfWork.SaveChangesAsync();

            return invoice;
        }

        public async Task<bool> CancelInvoiceAsync(int id, string reason)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(id);
            if (invoice == null)
                return false;

            invoice.Status = InvoiceStatus.Cancelled;
            invoice.Notes = string.IsNullOrEmpty(invoice.Notes) ? $"Cancelled: {reason}" : $"{invoice.Notes}\nCancelled: {reason}";
            invoice.UpdatedAt = DateTime.UtcNow;

            _invoiceRepository.Update(invoice);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteInvoiceAsync(int id)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(id);
            if (invoice == null)
                return false;

            // Check if invoice has payments
            var payments = await GetInvoicePaymentsAsync(id);
            if (payments.Any())
                throw new Exception("Cannot delete invoice with existing payments");

            _invoiceRepository.Delete(invoice);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        // ========================
        // Invoice Items
        // ========================

        public async Task<InvoiceItem> AddInvoiceItemAsync(InvoiceItem item)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);
            if (product == null)
                throw new Exception("Product not found");

            item.ProductNameSnapshot = product.Name;
            if (item.UnitPrice <= 0)
                item.UnitPrice = product.Price;
            item.TotalPrice = item.Quantity * item.UnitPrice;

            await _invoiceItemRepository.AddAsync(item);
            await _unitOfWork.SaveChangesAsync();

            await RecalculateInvoiceTotalAsync(item.InvoiceId);

            return item;
        }

        public async Task<InvoiceItem> UpdateInvoiceItemAsync(InvoiceItem item)
        {
            var existing = await _invoiceItemRepository.GetByIdAsync(item.Id);
            if (existing == null)
                throw new Exception("Invoice item not found");

            existing.Quantity = item.Quantity;
            existing.UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : existing.UnitPrice;
            existing.TotalPrice = existing.Quantity * existing.UnitPrice;

            _invoiceItemRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            await RecalculateInvoiceTotalAsync(existing.InvoiceId);

            return existing;
        }

        public async Task<bool> RemoveInvoiceItemAsync(int itemId)
        {
            var item = await _invoiceItemRepository.GetByIdAsync(itemId);
            if (item == null)
                return false;

            var invoiceId = item.InvoiceId;
            _invoiceItemRepository.Delete(item);
            await _unitOfWork.SaveChangesAsync();

            await RecalculateInvoiceTotalAsync(invoiceId);

            return true;
        }

        public async Task<IEnumerable<InvoiceItem>> GetInvoiceItemsAsync(int invoiceId)
        {
            return await _invoiceItemRepository.GetAllAsync(
                predicate: ii => ii.InvoiceId == invoiceId,
                include: q => q.Include(ii => ii.Product),
                orderBy: q => q.OrderBy(ii => ii.Id),
                asNoTracking: true);
        }

        private async Task RecalculateInvoiceTotalAsync(int invoiceId)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
            if (invoice == null) return;

            var items = await GetInvoiceItemsAsync(invoiceId);
            invoice.SubTotal = items.Sum(i => i.TotalPrice);
            invoice.TotalAmount = invoice.SubTotal - invoice.Discount + invoice.Tax + invoice.ShippingCost;

            _invoiceRepository.Update(invoice);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Payments
        // ========================

        public async Task<Payment> AddPaymentAsync(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber = null, string? createdBy = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
                if (invoice == null)
                    throw new Exception("Invoice not found");

                var paymentMethod = await _paymentService.GetPaymentMethodByIdAsync(paymentMethodId);
                if (paymentMethod == null)
                    throw new Exception("Payment method not found");

                if (amount <= 0)
                    throw new Exception("Payment amount must be greater than zero");

                decimal remainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                if (amount > remainingAmount)
                    throw new Exception($"Payment amount cannot exceed remaining amount: {remainingAmount:C}");

                var payment = new Payment
                {
                    InvoiceId = invoiceId,
                    PaymentMethodId = paymentMethodId,
                    Amount = amount,
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentTransactionStatus.Success,
                    ReferenceNumber = referenceNumber,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                await _paymentRepository.AddAsync(payment);
                await _unitOfWork.SaveChangesAsync();

                // Update invoice paid amount
                invoice.PaidAmount = (await GetInvoicePaymentsAsync(invoiceId)).Sum(p => p.Amount);
                invoice.UpdatedAt = DateTime.UtcNow;

                if (invoice.PaidAmount >= invoice.TotalAmount)
                {
                    invoice.PaymentStatus = PaymentStatus.Paid;
                    invoice.Status = InvoiceStatus.Paid;
                    invoice.PaidAt = DateTime.UtcNow;
                }
                else if (invoice.PaidAmount > 0)
                {
                    invoice.PaymentStatus = PaymentStatus.Partial;
                }

                _invoiceRepository.Update(invoice);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                return payment;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Payment> ProcessPaymentAsync(int invoiceId, decimal amount, int paymentMethodId, string? referenceNumber = null)
        {
            return await AddPaymentAsync(invoiceId, paymentMethodId, amount, referenceNumber, "System");
        }

        public async Task<bool> RefundPaymentAsync(int paymentId, decimal amount, string reason)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var originalPayment = await _paymentRepository.GetByIdAsync(paymentId);
                if (originalPayment == null)
                    throw new Exception("Payment not found");

                if (amount <= 0)
                    throw new Exception("Refund amount must be greater than zero");

                if (amount > originalPayment.Amount)
                    throw new Exception("Refund amount cannot exceed original payment amount");

                var refundPayment = new Payment
                {
                    InvoiceId = originalPayment.InvoiceId,
                    PaymentMethodId = originalPayment.PaymentMethodId,
                    Amount = -amount,
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentTransactionStatus.Refunded,
                    ReferenceNumber = string.IsNullOrEmpty(originalPayment.ReferenceNumber)
                        ? $"REFUND-{originalPayment.Id}"
                        : $"REFUND-{originalPayment.ReferenceNumber}",
                    Notes = reason,
                    RefundedFromPaymentId = paymentId,
                    CreatedAt = DateTime.UtcNow
                };

                await _paymentRepository.AddAsync(refundPayment);
                await _unitOfWork.SaveChangesAsync();

                // Update original payment status if fully refunded
                var totalRefunded = (await _paymentRepository.GetAllAsync(
                    predicate: p => p.RefundedFromPaymentId == paymentId,
                    asNoTracking: true)).Sum(p => Math.Abs(p.Amount));

                if (totalRefunded >= originalPayment.Amount)
                {
                    originalPayment.Status = PaymentTransactionStatus.Refunded;
                    originalPayment.UpdatedAt = DateTime.UtcNow;
                    _paymentRepository.Update(originalPayment);
                }

                // Update invoice
                var invoice = await _invoiceRepository.GetByIdAsync(originalPayment.InvoiceId);
                if (invoice != null)
                {
                    invoice.PaidAmount = (await GetInvoicePaymentsAsync(invoice.Id)).Sum(p => p.Amount);
                    invoice.UpdatedAt = DateTime.UtcNow;

                    if (invoice.PaidAmount <= 0)
                    {
                        invoice.PaymentStatus = PaymentStatus.Pending;
                        invoice.Status = InvoiceStatus.Issued;
                    }
                    else if (invoice.PaidAmount < invoice.TotalAmount)
                    {
                        invoice.PaymentStatus = PaymentStatus.Partial;
                    }

                    _invoiceRepository.Update(invoice);
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IEnumerable<Payment>> GetInvoicePaymentsAsync(int invoiceId)
        {
            return await _paymentRepository.GetAllAsync(
                predicate: p => p.InvoiceId == invoiceId && p.Status != PaymentTransactionStatus.Refunded && p.Amount > 0,
                include: q => q.Include(p => p.PaymentMethod),
                orderBy: q => q.OrderByDescending(p => p.PaymentDate),
                asNoTracking: true);
        }

        // ========================
        // Reports & Statistics
        // ========================

        public async Task<byte[]> ExportInvoicesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var invoices = await GetAllInvoicesAsync(fromDate, toDate);

            var csv = new StringBuilder();
            csv.AppendLine("Invoice Number,Date,Customer,Status,Subtotal,Discount,Tax,Shipping,Total,Paid Amount,Remaining");

            foreach (var invoice in invoices)
            {
                var customerName = invoice.Customer?.FullName ?? "Walk-in Customer";
                csv.AppendLine($"\"{invoice.InvoiceNumber}\",\"{invoice.InvoiceDate:yyyy-MM-dd HH:mm}\",\"{customerName}\",\"{invoice.Status}\",{invoice.SubTotal:F3},{invoice.Discount:F3},{invoice.Tax:F3},{invoice.ShippingCost:F3},{invoice.TotalAmount:F3},{invoice.PaidAmount:F3},{invoice.RemainingAmount:F3}");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<Dictionary<string, decimal>> GetPaymentMethodSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await _paymentRepository.GetAllAsync(
                predicate: p => p.Status == PaymentTransactionStatus.Success && p.Amount > 0,
                include: q => q.Include(p => p.PaymentMethod),
                asNoTracking: true);

            var query = payments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.PaymentDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(p => p.PaymentDate <= toDate.Value);

            var result = query
                .GroupBy(p => p.PaymentMethodId)
                .Select(g => new
                {
                    MethodId = g.Key,
                    Total = g.Sum(p => p.Amount)
                })
                .ToList();

            var summary = new Dictionary<string, decimal>();
            foreach (var item in result)
            {
                var method = await _paymentService.GetPaymentMethodByIdAsync(item.MethodId);
                var methodName = method?.Name ?? $"Method {item.MethodId}";
                summary[methodName] = item.Total;
            }

            return summary;
        }

        public async Task<decimal> GetTotalRevenueAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await _paymentRepository.GetAllAsync(
                predicate: p => p.Status == PaymentTransactionStatus.Success && p.Amount > 0,
                asNoTracking: true);

            var query = payments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.PaymentDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(p => p.PaymentDate <= toDate.Value);

            return query.Sum(p => p.Amount);
        }

        public async Task<decimal> GetOutstandingAmountAsync()
        {
            var invoices = await GetAllInvoicesAsync();
            return invoices.Sum(i => i.RemainingAmount);
        }

        public async Task<Dictionary<string, int>> GetInvoiceStatusStatisticsAsync()
        {
            var invoices = await GetAllInvoicesAsync();
            return invoices
                .GroupBy(i => i.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<string, decimal>> GetDailyRevenueAsync(int days = 30)
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);
            var payments = await _paymentRepository.GetAllAsync(
                predicate: p => p.PaymentDate >= fromDate && p.Status == PaymentTransactionStatus.Success && p.Amount > 0,
                asNoTracking: true);

            return payments
                .GroupBy(p => p.PaymentDate.ToString("yyyy-MM-dd"))
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        }

        public async Task<Dictionary<string, int>> GetMonthlyRevenueAsync(int year)
        {
            var fromDate = new DateTime(year, 1, 1);
            var toDate = new DateTime(year, 12, 31);

            var payments = await _paymentRepository.GetAllAsync(
                predicate: p => p.PaymentDate >= fromDate && p.PaymentDate <= toDate && p.Status == PaymentTransactionStatus.Success && p.Amount > 0,
                asNoTracking: true);

            return payments
                .GroupBy(p => p.PaymentDate.ToString("MMMM yyyy"))
                .ToDictionary(g => g.Key, g => (int)g.Sum(p => p.Amount));
        }

        // ========================
        // Private Helpers
        // ========================

        private async Task<string> GenerateInvoiceNumberAsync()
        {
            var allInvoices = await _invoiceRepository.GetAllAsync(
                orderBy: q => q.OrderByDescending(i => i.Id),
                asNoTracking: true);

            var lastInvoice = allInvoices.FirstOrDefault();

            if (lastInvoice == null || string.IsNullOrEmpty(lastInvoice.InvoiceNumber))
                return $"INV-{DateTime.Now:yyyyMMdd}-0001";

            var parts = lastInvoice.InvoiceNumber.Split('-');
            if (parts.Length == 3 && parts[1] == DateTime.Now.ToString("yyyyMMdd"))
            {
                if (int.TryParse(parts[2], out int num))
                    return $"INV-{DateTime.Now:yyyyMMdd}-{(num + 1):D4}";
            }

            return $"INV-{DateTime.Now:yyyyMMdd}-0001";
        }
    }
}