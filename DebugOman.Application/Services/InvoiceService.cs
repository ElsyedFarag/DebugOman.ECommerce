using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Invoices;
using DebugOman.Application.ViewModels.Payments;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class InvoiceService(
        IUnitOfWork unitOfWork,
        IPaymentService paymentService,
        IPaymentMethodService paymentMethodService) 
        : IInvoiceService
    {
        public async Task<InvoiceDetailsViewModel?> GetInvoiceByIdAsync(int id)
        {
            var invoice = await unitOfWork.Repository<Invoice>().FirstOrDefaultAsync(
                predicate: i => i.Id == id,
                include: q => q
                    .Include(i => i.Customer)
                    .Include(i => i.Cashier)
                    .Include(i => i.Order)
                    .Include(i => i.InvoiceItems)
                        .ThenInclude(ii => ii.Product)
                    .Include(i => i.Payments)
                        .ThenInclude(p => p.PaymentMethod),
                asNoTracking: true);

            if (invoice == null)
                return null;

            return MapToDetailsViewModel(invoice);
        }

        public async Task<IEnumerable<Invoice>> GetAllInvoicesAsync(DateTime? fromDate = null, DateTime? toDate = null, InvoiceStatus? status = null)
        {
            var invoices = await unitOfWork.Repository<Invoice>().GetAllAsync(
                predicate: i => (fromDate == null || i.InvoiceDate.Date >= fromDate.Value.Date) &&
                                (toDate == null || i.InvoiceDate.Date <= toDate.Value.Date) &&
                                (status == null || i.Status == status),
                include: q => q
                    .Include(i => i.Customer)
                    .Include(i => i.Cashier)
                    .Include(i => i.Payments),
                orderBy: q => q.OrderByDescending(i => i.InvoiceDate),
                asNoTracking: true);

            return invoices.ToList();
        }

        public async Task<IEnumerable<Invoice>> GetFilteredInvoicesAsync(InvoiceFilterViewModel filter)
        {
            var query = unitOfWork.Repository<Invoice>()
                .Query()
                .Include(i => i.Customer)
                .Include(i => i.Cashier)
                .Include(i => i.Payments)
                .AsNoTracking();

            if (filter.FromDate.HasValue)
                query = query.Where(i => i.InvoiceDate.Date >= filter.FromDate.Value.Date);

            if (filter.ToDate.HasValue)
                query = query.Where(i => i.InvoiceDate.Date <= filter.ToDate.Value.Date);

            if (filter.Status.HasValue)
                query = query.Where(i => i.Status == filter.Status.Value);

            if (filter.CustomerId.HasValue)
                query = query.Where(i => i.CustomerId == filter.CustomerId.Value);

            if (!string.IsNullOrWhiteSpace(filter.InvoiceNumber))
                query = query.Where(i => i.InvoiceNumber.Contains(filter.InvoiceNumber));

            return await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        }

        public async Task<InvoiceDetailsViewModel> CreateInvoiceFromOrderAsync(int orderId)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                    predicate: o => o.Id == orderId,
                    include: q => q
                        .Include(o => o.Customer)
                        .Include(o => o.Cashier)
                        .Include(o => o.OrderLines)
                            .ThenInclude(ol => ol.Product),
                    asNoTracking: true);

                if (order == null)
                    throw new Exception($"Order with ID {orderId} not found");

                var existingInvoice = await unitOfWork.Repository<Invoice>().FirstOrDefaultAsync(
                    predicate: i => i.OrderId == orderId,
                    asNoTracking: true);

                if (existingInvoice != null)
                    throw new Exception("Invoice already exists for this order");

                var invoice = new Invoice
                {
                    InvoiceNumber = await GenerateInvoiceNumberAsync(),
                    OrderId = orderId,
                    CustomerId = order.CustomerId,
                    CashierId = order.CashierId,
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

                await unitOfWork.Repository<Invoice>().AddAsync(invoice);
                await unitOfWork.SaveChangesAsync();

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
                    await unitOfWork.Repository<InvoiceItem>().AddAsync(invoiceItem);
                }

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetInvoiceDetailsAsync(invoice.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<InvoiceDetailsViewModel> CreateInvoiceAsync(CreateInvoiceViewModel model)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                if (model.InvoiceItems == null || !model.InvoiceItems.Any())
                    throw new InvalidOperationException("Invoice must have at least one item.");

                var invoiceNumber = await GenerateInvoiceNumberAsync();

                var subTotal = model.InvoiceItems.Sum(i => i.TotalPrice);
                var totalAmount = subTotal - model.Discount + model.Tax + model.ShippingCost;

                var invoice = new Invoice
                {
                    InvoiceNumber = invoiceNumber,
                    CustomerId = model.CustomerId,
                    CashierId = model.CashierId,
                    OrderId = model.OrderId,
                    InvoiceDate = DateTime.UtcNow,
                    Status = InvoiceStatus.Issued,
                    PaymentStatus = PaymentStatus.Pending,
                    SubTotal = subTotal,
                    Discount = model.Discount,
                    Tax = model.Tax,
                    ShippingCost = model.ShippingCost,
                    TotalAmount = totalAmount,
                    PaidAmount = 0,
                    Notes = model.Notes,
                    CreatedAt = DateTime.UtcNow
                };

                await unitOfWork.Repository<Invoice>().AddAsync(invoice);
                await unitOfWork.SaveChangesAsync();

                foreach (var item in model.InvoiceItems)
                {
                    var invoiceItem = new InvoiceItem
                    {
                        InvoiceId = invoice.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = item.TotalPrice,
                        ProductNameSnapshot = item.ProductNameSnapshot ?? item.ProductName ?? string.Empty
                    };
                    await unitOfWork.Repository<InvoiceItem>().AddAsync(invoiceItem);
                }

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetInvoiceDetailsAsync(invoice.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<InvoiceDetailsViewModel> UpdateInvoiceStatusAsync(int invoiceId, InvoiceStatus status)
        {
            var invoice = await unitOfWork.Repository<Invoice>().GetByIdAsync(invoiceId);
            if (invoice == null)
                throw new Exception("Invoice not found");

            invoice.Status = status;
            invoice.UpdatedAt = DateTime.UtcNow;

            if (status == InvoiceStatus.Paid)
            {
                invoice.PaidAt = DateTime.UtcNow;
                invoice.PaymentStatus = PaymentStatus.Paid;
            }

            unitOfWork.Repository<Invoice>().Update(invoice);
            await unitOfWork.SaveChangesAsync();

            return await GetInvoiceDetailsAsync(invoiceId);
        }

        public async Task<bool> CancelInvoiceAsync(int id, string reason)
        {
            var invoice = await unitOfWork.Repository<Invoice>().GetByIdAsync(id);
            if (invoice == null)
                return false;

            invoice.Status = InvoiceStatus.Cancelled;
            invoice.Notes = string.IsNullOrEmpty(invoice.Notes) ? $"Cancelled: {reason}" : $"{invoice.Notes}\nCancelled: {reason}";
            invoice.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Repository<Invoice>().Update(invoice);
            await unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteInvoiceAsync(int id)
        {
            var invoice = await unitOfWork.Repository<Invoice>().GetByIdAsync(id);
            if (invoice == null)
                return false;

            var payments = await paymentService.GetPaymentsByInvoiceAsync(id);
            if (payments.Any())
                throw new Exception("Cannot delete invoice with existing payments");

            unitOfWork.Repository<Invoice>().Delete(invoice);
            await unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<InvoiceItem> AddInvoiceItemAsync(InvoiceItem item)
        {
            var product = await unitOfWork.Repository<Product>().GetByIdAsync(item.ProductId);
            if (product == null)
                throw new Exception("Product not found");

            item.ProductNameSnapshot = product.Name;
            if (item.UnitPrice <= 0)
                item.UnitPrice = product.Price;
            item.TotalPrice = item.Quantity * item.UnitPrice;

            await unitOfWork.Repository<InvoiceItem>().AddAsync(item);
            await unitOfWork.SaveChangesAsync();

            await RecalculateInvoiceTotalAsync(item.InvoiceId);

            return item;
        }

        public async Task<InvoiceItem> UpdateInvoiceItemAsync(InvoiceItem item)
        {
            var existing = await unitOfWork.Repository<InvoiceItem>().GetByIdAsync(item.Id);
            if (existing == null)
                throw new Exception("Invoice item not found");

            existing.Quantity = item.Quantity;
            existing.UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : existing.UnitPrice;
            existing.TotalPrice = existing.Quantity * existing.UnitPrice;

            unitOfWork.Repository<InvoiceItem>().Update(existing);
            await unitOfWork.SaveChangesAsync();

            await RecalculateInvoiceTotalAsync(existing.InvoiceId);

            return existing;
        }

        public async Task<bool> RemoveInvoiceItemAsync(int itemId)
        {
            var item = await unitOfWork.Repository<InvoiceItem>().GetByIdAsync(itemId);
            if (item == null)
                return false;

            var invoiceId = item.InvoiceId;
            unitOfWork.Repository<InvoiceItem>().Delete(item);
            await unitOfWork.SaveChangesAsync();

            await RecalculateInvoiceTotalAsync(invoiceId);

            return true;
        }

        public async Task<IEnumerable<InvoiceItem>> GetInvoiceItemsAsync(int invoiceId)
        {
            return await unitOfWork.Repository<InvoiceItem>().GetAllAsync(
                predicate: ii => ii.InvoiceId == invoiceId,
                include: q => q.Include(ii => ii.Product),
                orderBy: q => q.OrderBy(ii => ii.Id),
                asNoTracking: true);
        }

        private async Task RecalculateInvoiceTotalAsync(int invoiceId)
        {
            var invoice = await unitOfWork.Repository<Invoice>().GetByIdAsync(invoiceId);
            if (invoice == null) return;

            var items = await GetInvoiceItemsAsync(invoiceId);
            invoice.SubTotal = items.Sum(i => i.TotalPrice);
            invoice.TotalAmount = invoice.SubTotal - invoice.Discount + invoice.Tax + invoice.ShippingCost;

            unitOfWork.Repository<Invoice>().Update(invoice);
            await unitOfWork.SaveChangesAsync();
        }

        public async Task<Payment> AddPaymentAsync(int invoiceId, int paymentMethodId, decimal amount, string? referenceNumber = null, string? createdBy = null)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                var invoice = await unitOfWork.Repository<Invoice>().GetByIdAsync(invoiceId);
                if (invoice == null)
                    throw new Exception("Invoice not found");

                var paymentMethod = await paymentMethodService.GetPaymentMethodByIdAsync(paymentMethodId);
                if (paymentMethod == null)
                    throw new Exception("Payment method not found");

                if (amount <= 0)
                    throw new Exception("Payment amount must be greater than zero");

                decimal remainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                if (amount > remainingAmount + 0.001m)
                    throw new Exception($"Payment amount cannot exceed remaining amount: {remainingAmount:F3} OMR");

                var payment = new Payment
                {
                    InvoiceId = invoiceId,
                    PaymentMethodId = paymentMethodId,
                    Amount = amount,
                    PaymentDate = DateTime.UtcNow,
                    Status = PaymentStatus.Paid,
                    ReferenceNumber = referenceNumber,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                await unitOfWork.Repository<Payment>().AddAsync(payment);
                await unitOfWork.SaveChangesAsync();

                var allPayments = await paymentService.GetPaymentsByInvoiceAsync(invoiceId);
                invoice.PaidAmount = allPayments.Where(p => !p.IsRefund).Sum(p => p.Amount);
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
                    if (invoice.Status == InvoiceStatus.Issued)
                        invoice.Status = InvoiceStatus.PartiallyPaid;
                }

                unitOfWork.Repository<Invoice>().Update(invoice);
                await unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                return payment;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<byte[]> ExportInvoicesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var invoices = await GetAllInvoicesAsync(fromDate, toDate, null);

            var csv = new StringBuilder();
            csv.AppendLine("Invoice Number,Date,Customer,Status,Subtotal,Discount,Tax,Shipping,Total,Paid Amount,Remaining");

            foreach (var invoice in invoices)
            {
                var customerName = invoice.Customer?.FullName ?? "Walk-in Customer";
                csv.AppendLine($"\"{invoice.InvoiceNumber}\",\"{invoice.InvoiceDate:yyyy-MM-dd HH:mm}\",\"{customerName}\",\"{invoice.Status}\",{invoice.SubTotal:F3},{invoice.Discount:F3},{invoice.Tax:F3},{invoice.ShippingCost:F3},{invoice.TotalAmount:F3},{invoice.PaidAmount:F3},{invoice.TotalAmount - invoice.PaidAmount:F3}");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<Dictionary<string, decimal>> GetPaymentMethodSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.Status == PaymentStatus.Paid && p.Amount > 0,
                include: q => q.Include(p => p.PaymentMethod),
                asNoTracking: true);

            var query = payments.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(p => p.PaymentDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(p => p.PaymentDate <= toDate.Value);

            var result = query
                .GroupBy(p => p.PaymentMethodId)
                .Select(g => new { MethodId = g.Key, Total = g.Sum(p => p.Amount) })
                .ToList();

            var summary = new Dictionary<string, decimal>();
            foreach (var item in result)
            {
                var method = await paymentMethodService.GetPaymentMethodByIdAsync(item.MethodId);
                var methodName = method?.Name ?? $"Method {item.MethodId}";
                summary[methodName] = item.Total;
            }

            return summary;
        }

        public async Task<decimal> GetTotalRevenueAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var payments = await unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.Status == PaymentStatus.Paid && p.Amount > 0,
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
            var invoices = await GetAllInvoicesAsync(null, null, null);
            return invoices.Sum(i => i.TotalAmount - i.PaidAmount);
        }

        public async Task<Dictionary<string, int>> GetInvoiceStatusStatisticsAsync()
        {
            var invoices = await GetAllInvoicesAsync(null, null, null);
            return invoices
                .GroupBy(i => i.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<string, decimal>> GetDailyRevenueAsync(int days = 30)
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);
            var payments = await unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.PaymentDate >= fromDate && p.Status == PaymentStatus.Paid && p.Amount > 0,
                asNoTracking: true);

            return payments
                .GroupBy(p => p.PaymentDate.ToString("yyyy-MM-dd"))
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        }

        public async Task<Dictionary<string, int>> GetMonthlyRevenueAsync(int year)
        {
            var fromDate = new DateTime(year, 1, 1);
            var toDate = new DateTime(year, 12, 31, 23, 59, 59);

            var payments = await unitOfWork.Repository<Payment>().GetAllAsync(
                predicate: p => p.PaymentDate >= fromDate && p.PaymentDate <= toDate && p.Status == PaymentStatus.Paid && p.Amount > 0,
                asNoTracking: true);

            return payments
                .GroupBy(p => p.PaymentDate.ToString("MMMM yyyy"))
                .ToDictionary(g => g.Key, g => (int)g.Sum(p => p.Amount));
        }

        public async Task<string> GenerateInvoiceNumberAsync()
        {
            var allInvoices = await unitOfWork.Repository<Invoice>().GetAllAsync(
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

        public async Task<InvoiceDetailsViewModel> GetInvoiceDetailsAsync(int id)
        {
            var invoice = await unitOfWork.Repository<Invoice>()
                .Query()
                .Include(i => i.Customer)
                .Include(i => i.Cashier)
                .Include(i => i.Order)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .Include(i => i.Payments)
                    .ThenInclude(p => p.PaymentMethod)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
                throw new KeyNotFoundException($"Invoice with ID {id} not found.");

            return MapToDetailsViewModel(invoice);
        }

        private InvoiceDetailsViewModel MapToDetailsViewModel(Invoice invoice)
        {
            return new InvoiceDetailsViewModel
            {
                Id = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                CustomerId = invoice.CustomerId,
                CashierId = invoice.CashierId,
                OrderId = invoice.OrderId,
                InvoiceDate = invoice.InvoiceDate,
                PaidAt = invoice.PaidAt,
                Status = invoice.Status,
                PaymentStatus = invoice.PaymentStatus,
                SubTotal = invoice.SubTotal,
                Discount = invoice.Discount,
                Tax = invoice.Tax,
                ShippingCost = invoice.ShippingCost,
                TotalAmount = invoice.TotalAmount,
                PaidAmount = invoice.PaidAmount,
                Notes = invoice.Notes,
                CreatedAt = invoice.CreatedAt,
                UpdatedAt = invoice.UpdatedAt,

                Customer = invoice.Customer != null ? new CustomerInfoViewModel
                {
                    Id = invoice.Customer.Id,
                    FullName = invoice.Customer.FullName,
                    Email = invoice.Customer.Email,
                    PhoneNumber = invoice.Customer.PhoneNumber
                } : null,

                Cashier = invoice.Cashier != null ? new CashierInfoViewModel
                {
                    Id = invoice.Cashier.Id,
                    FullName = invoice.Cashier.FullName
                } : null,

                Order = invoice.Order != null ? new OrderInfoViewModel
                {
                    Id = invoice.Order.Id,
                    OrderNumber = invoice.Order.OrderNumber
                } : null,

                InvoiceItems = invoice.InvoiceItems.Select(item => new InvoiceItemDetailsViewModel
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductNameSnapshot = item.ProductNameSnapshot,
                    ProductName = item.Product?.Name,
                    ProductSku = item.Product?.Sku,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice
                }).ToList(),

                Payments = invoice.Payments.Select(payment => new PaymentDetailsViewModel
                {
                    Id = payment.Id,
                    Amount = payment.Amount,
                    PaymentDate = payment.PaymentDate,
                    Status = payment.Status.ToString(),
                    StatusColor = GetPaymentStatusColor(payment.Status),
                    InvoiceId = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    InvoiceTotalAmount = invoice.TotalAmount,
                    InvoicePaidAmount = invoice.PaidAmount,
                    InvoiceRemainingAmount = invoice.TotalAmount - invoice.PaidAmount,
                    InvoiceStatus = invoice.Status.ToString(),
                    CustomerName = invoice.Customer?.FullName ?? "-",
                    CustomerEmail = invoice.Customer?.Email ?? "-",
                    CustomerPhone = invoice.Customer?.PhoneNumber ?? "-",
                    PaymentMethodId = payment.PaymentMethodId,
                    PaymentMethodName = payment.PaymentMethod?.Name ?? "-",
                    PaymentMethodDescription = payment.PaymentMethod?.Description,
                    ReferenceNumber = payment.ReferenceNumber,
                    TransactionId = payment.TransactionId,
                    Notes = payment.Notes,
                    CreatedBy = payment.CreatedBy,
                    CreatedAt = payment.CreatedAt,
                    UpdatedAt = payment.UpdatedAt,
                    RefundedFromPaymentId = payment.RefundedFromPaymentId,
                    Refunds = new List<PaymentRefundViewModel>(),
                    Transactions = new List<GatewayTransactionViewModel>()
                }).ToList()
            };
        }

        private string GetPaymentStatusColor(PaymentStatus status)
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

        public async Task<InvoiceDetailsViewModel?> GetInvoiceByOrderIdAsync(int orderId)
        {
            var invoice = await unitOfWork.Repository<Invoice>()
                            .Query()
                            .Include(i => i.Customer)
                            .Include(i => i.Cashier)
                            .Include(i => i.Order)
                            .Include(i => i.InvoiceItems)
                                .ThenInclude(ii => ii.Product)
                            .Include(i => i.Payments)
                                .ThenInclude(p => p.PaymentMethod)
                            .FirstOrDefaultAsync(i => i.OrderId == orderId);

            if (invoice == null)
                throw new KeyNotFoundException($"Invoice with Order ID {orderId} not found.");

            return MapToDetailsViewModel(invoice);
        }
    }
}