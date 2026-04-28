using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Quotations;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class QuotationService : IQuotationService
    {
        private readonly IOrderService _orderService;
        private readonly IUnitOfWork _unitOfWork;

        public QuotationService(
            IOrderService orderService,
            IUnitOfWork unitOfWork)
        {
            _orderService = orderService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Quotation?> GetQuotationByIdAsync(int id)
        {
            var quotation = await _unitOfWork.Repository<Quotation>()
                .Query()
                .Include(q => q.Customer)
                .Include(q => q.SalesPerson)
                .Include(q => q.Items)
                    .ThenInclude(i => i.Product)
                .Include(q => q.Histories)
                .FirstOrDefaultAsync(q => q.Id == id && !q.IsDeleted);

            return quotation;
        }

        public async Task<IEnumerable<QuotationViewModel>> GetAllQuotationsAsync(DateTime? fromDate = null, DateTime? toDate = null, QuotationStatus? status = null)
        {
            var query = _unitOfWork.Repository<Quotation>()
                .Query()
                .Include(q => q.Customer)
                .Include(q => q.SalesPerson)
                .Where(q => !q.IsDeleted);

            if (fromDate.HasValue)
                query = query.Where(q => q.QuotationDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(q => q.QuotationDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                query = query.Where(q => q.Status == status.Value);

            var quotations = await query.OrderByDescending(q => q.QuotationDate).ToListAsync();

            return quotations.Select(q => new QuotationViewModel
            {
                Id = q.Id,
                QuotationNumber = q.QuotationNumber,
                QuotationDate = q.QuotationDate,
                ValidUntil = q.ValidUntil,
                CustomerName = q.Customer?.FullName ?? "N/A",
                SalesPersonName = q.SalesPerson?.FullName ?? "N/A",
                Type = q.Type,
                Status = q.Status,
                TotalAmount = q.TotalAmount
            });
        }

        public async Task<Quotation> CreateQuotationAsync(CreateQuotationViewModel createQuotationViewModel)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var customer = await _unitOfWork.Repository<Customer>().GetByIdAsync(createQuotationViewModel.CustomerId);
                if (customer == null)
                    throw new Exception("Customer not found");

                if (createQuotationViewModel.SalesPersonId.HasValue)
                {
                    var salesPerson = await _unitOfWork.Repository<Employee>().GetByIdAsync(createQuotationViewModel.SalesPersonId.Value);
                    if (salesPerson == null)
                        throw new Exception("Sales person not found");
                }

                var utcNow = DateTime.UtcNow;
                var quotationDate = DateTime.SpecifyKind(createQuotationViewModel.QuotationDate, DateTimeKind.Utc);
                var validUntil = DateTime.SpecifyKind(createQuotationViewModel.ValidUntil, DateTimeKind.Utc);

                var quotation = new Quotation
                {
                    QuotationNumber = await GenerateQuotationNumberAsync(),
                    CreatedAt = utcNow,
                    UpdatedAt = utcNow,
                    Status = QuotationStatus.Draft,
                    Type = createQuotationViewModel.Type,
                    CustomerId = createQuotationViewModel.CustomerId,
                    SalesPersonId = createQuotationViewModel.SalesPersonId,
                    QuotationDate = quotationDate,
                    ValidUntil = validUntil,
                    CustomerNotes = createQuotationViewModel.CustomerNotes,
                    InternalNotes = createQuotationViewModel.InternalNotes,
                    TermsAndConditions = createQuotationViewModel.TermsAndConditions,
                    PaymentTerms = createQuotationViewModel.PaymentTerms,
                    DeliveryTerms = createQuotationViewModel.DeliveryTerms,
                    DeliveryAddress = createQuotationViewModel.DeliveryAddress,
                    DiscountPercentage = Math.Clamp(createQuotationViewModel.DiscountPercentage, 0, 100),
                    TaxRate = Math.Clamp(createQuotationViewModel.TaxRate, 0, 100),
                    ShippingCost = Math.Max(0, createQuotationViewModel.ShippingCost),
                    CreatedBy = createQuotationViewModel.CreatedBy,
                    IsActive = true,
                    IsDeleted = false,
                    Items = new List<QuotationItem>()
                };

                await _unitOfWork.Repository<Quotation>().AddAsync(quotation);
                await _unitOfWork.SaveChangesAsync();

                var processedItems = new List<QuotationItem>();

                foreach (var item in createQuotationViewModel.Items)
                {
                    var newItem = new QuotationItem
                    {
                        QuotationId = quotation.Id,
                        Quantity = Math.Max(1, item.Quantity),
                        DiscountPerUnit = Math.Max(0, item.DiscountPerUnit),
                        LineDiscountPercentage = Math.Clamp(item.LineDiscountPercentage, 0, 100),
                        Notes = item.Notes ?? string.Empty,
                        CreatedAt = utcNow
                    };

                    if (quotation.Type == QuotationType.Standard && item.ProductId.HasValue && item.ProductId > 0)
                    {
                        var product = await _unitOfWork.Repository<Product>().GetByIdAsync(item.ProductId.Value);
                        if (product != null)
                        {
                            newItem.ProductId = product.Id;
                            newItem.ProductName = product.Name ?? "Unknown Product";
                            newItem.ProductSku = product.Sku ?? string.Empty;
                            newItem.ProductDescription = product.LongDescription ?? string.Empty;
                            newItem.UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : product.Price;
                        }
                        else
                        {
                            throw new Exception($"Product with ID {item.ProductId} not found");
                        }
                    }
                    else
                    {
                        newItem.ProductId = null;
                        newItem.ProductName = string.IsNullOrEmpty(item.ProductName) ? "Manual Item" : item.ProductName.Trim();
                        newItem.ProductSku = item.ProductSku ?? string.Empty;
                        newItem.ProductDescription = item.ProductDescription ?? string.Empty;
                        newItem.UnitPrice = Math.Max(0.01m, item.UnitPrice);
                    }

                    if (newItem.UnitPrice <= 0)
                        throw new Exception($"Product '{newItem.ProductName}' must have a valid unit price greater than 0");

                    processedItems.Add(newItem);
                    await _unitOfWork.Repository<QuotationItem>().AddAsync(newItem);
                }

                await _unitOfWork.SaveChangesAsync();

                quotation.Items = processedItems;
                quotation.CalculateTotals();

                _unitOfWork.Repository<Quotation>().Update(quotation);
                await _unitOfWork.SaveChangesAsync();

                await AddHistoryAsync(quotation.Id, QuotationStatus.Draft, QuotationStatus.Draft,
                    $"Quotation created with {processedItems.Count} item(s)",
                    quotation.CreatedBy ?? "System");

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return quotation;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception($"Failed to create quotation: {ex.Message}", ex);
            }
        }

        public async Task UpdateQuotationAsync(Quotation quotation)
        {
            var existing = await _unitOfWork.Repository<Quotation>()
                .Query()
                .Include(q => q.Items)
                .FirstOrDefaultAsync(q => q.Id == quotation.Id && !q.IsDeleted);

            if (existing == null)
                throw new Exception("Quotation not found");

            if (existing.Status != QuotationStatus.Draft)
                throw new Exception($"Cannot modify quotation with status: {existing.Status}");

            existing.Type = quotation.Type;
            existing.CustomerId = quotation.CustomerId;
            existing.SalesPersonId = quotation.SalesPersonId;
            existing.ValidUntil = quotation.ValidUntil;
            existing.DiscountPercentage = quotation.DiscountPercentage;
            existing.TaxRate = quotation.TaxRate;
            existing.ShippingCost = quotation.ShippingCost;
            existing.CustomerNotes = quotation.CustomerNotes;
            existing.InternalNotes = quotation.InternalNotes;
            existing.TermsAndConditions = quotation.TermsAndConditions;
            existing.PaymentTerms = quotation.PaymentTerms;
            existing.DeliveryTerms = quotation.DeliveryTerms;
            existing.DeliveryAddress = quotation.DeliveryAddress;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = quotation.UpdatedBy;

            existing.CalculateTotals();

            _unitOfWork.Repository<Quotation>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> DeleteQuotationAsync(int id)
        {
            var quotation = await _unitOfWork.Repository<Quotation>().GetByIdAsync(id);
            if (quotation == null)
                return false;

            _unitOfWork.Repository<Quotation>().Delete(quotation);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteQuotationAsync(int id)
        {
            var quotation = await _unitOfWork.Repository<Quotation>().GetByIdAsync(id);
            if (quotation == null)
                return false;

            quotation.IsDeleted = true;
            quotation.DeletedAt = DateTime.UtcNow;
            quotation.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Quotation>().Update(quotation);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<Quotation> UpdateQuotationStatusAsync(int quotationId, QuotationStatus status, string? note = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var quotation = await _unitOfWork.Repository<Quotation>()
                    .Query()
                    .Include(q => q.Items)
                    .FirstOrDefaultAsync(q => q.Id == quotationId && !q.IsDeleted);

                if (quotation == null)
                    throw new Exception("Quotation not found");

                var oldStatus = quotation.Status;

                if (!IsValidStatusTransition(oldStatus, status))
                    throw new Exception($"Invalid status transition from {oldStatus} to {status}");

                switch (status)
                {
                    case QuotationStatus.Sent:
                        quotation.SentDate = DateTime.UtcNow;
                        break;
                    case QuotationStatus.Accepted:
                        quotation.AcceptedDate = DateTime.UtcNow;
                        break;
                    case QuotationStatus.Expired:
                        quotation.ExpiryDate = DateTime.UtcNow;
                        break;
                    case QuotationStatus.Rejected:
                        quotation.RejectedDate = DateTime.UtcNow;
                        break;
                }

                quotation.Status = status;
                quotation.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Quotation>().Update(quotation);
                await _unitOfWork.SaveChangesAsync();
                await AddHistoryAsync(quotationId, oldStatus, status, note ?? $"Status changed to {status}", "System");
                await transaction.CommitAsync();

                return quotation;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Quotation> SendQuotationAsync(int quotationId)
            => await UpdateQuotationStatusAsync(quotationId, QuotationStatus.Sent, "Quotation sent to customer");

        public async Task<Quotation> AcceptQuotationAsync(int quotationId)
            => await UpdateQuotationStatusAsync(quotationId, QuotationStatus.Accepted, "Customer accepted quotation");

        public async Task<Quotation> RejectQuotationAsync(int quotationId, string? reason = null)
            => await UpdateQuotationStatusAsync(quotationId, QuotationStatus.Rejected,
                string.IsNullOrEmpty(reason) ? "Customer rejected quotation" : $"Customer rejected quotation: {reason}");

        public async Task<Quotation> ExpireQuotationAsync(int quotationId)
            => await UpdateQuotationStatusAsync(quotationId, QuotationStatus.Expired, "Quotation expired");

        public async Task<Order> ConvertToOrderAsync(int quotationId, int? cashierId = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var quotation = await GetQuotationByIdAsync(quotationId);
                if (quotation == null)
                    throw new Exception("Quotation not found");

                if (!quotation.CanBeConvertedToOrder())
                    throw new Exception($"Cannot convert quotation with status: {quotation.Status}");

                await _unitOfWork.Repository<QuotationItem>()
                    .Query()
                    .Where(i => i.QuotationId == quotationId)
                    .LoadAsync();

                var order = new Order
                {
                    OrderNumber = await _orderService.GenerateOrderNumberAsync(),
                    Source = OrderSource.Quotation,
                    CustomerId = quotation.CustomerId,
                    CashierId = cashierId,
                    OrderDate = DateTime.UtcNow,
                    SubTotal = quotation.Subtotal,
                    Discount = quotation.DiscountAmount,
                    Tax = quotation.TaxAmount,
                    ShippingCost = quotation.ShippingCost,
                    TotalAmount = quotation.TotalAmount,
                    Notes = $"Converted from Quotation: {quotation.QuotationNumber}\n{quotation.CustomerNotes}",
                    Status = OrderStatus.Draft,
                    PaymentStatus = PaymentStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<Order>().AddAsync(order);
                await _unitOfWork.SaveChangesAsync();

                foreach (var item in quotation.Items)
                {
                    if (!item.ProductId.HasValue || item.ProductId.Value <= 0)
                    {
                        continue;
                    }

                    var orderLine = new OrderLine
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId.Value,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice - item.DiscountPerUnit,
                        TotalPrice = item.TotalPrice,
                        ProductNameSnapshot = item.ProductName,
                    };
                    await _unitOfWork.Repository<OrderLine>().AddAsync(orderLine);
                }

                await _unitOfWork.SaveChangesAsync();

                quotation.Status = QuotationStatus.Converted;
                quotation.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.Repository<Quotation>().Update(quotation);
                await _unitOfWork.SaveChangesAsync();

                await AddHistoryAsync(quotationId, QuotationStatus.Accepted, QuotationStatus.Converted,
                    $"Converted to Order: {order.OrderNumber}", "System");

                await transaction.CommitAsync();
                return order;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public bool IsQuotationValid(Quotation quotation) => quotation.IsValid();

        public async Task<decimal> CalculateQuotationTotalAsync(int quotationId)
        {
            var items = await _unitOfWork.Repository<QuotationItem>()
                .Query()
                .Where(i => i.QuotationId == quotationId)
                .ToListAsync();
            return items.Sum(i => i.TotalPrice);
        }

        public async Task<IEnumerable<QuotationHistory>> GetQuotationHistoryAsync(int quotationId)
        {
            return await _unitOfWork.Repository<QuotationHistory>()
                .Query()
                .Where(h => h.QuotationId == quotationId)
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();
        }

        private async Task AddHistoryAsync(int quotationId, QuotationStatus previousStatus, QuotationStatus newStatus, string note, string changedBy)
        {
            var history = new QuotationHistory
            {
                QuotationId = quotationId,
                PreviousStatus = previousStatus,
                NewStatus = newStatus,
                ChangeNote = note,
                ChangedBy = changedBy,
                ChangedAt = DateTime.UtcNow
            };
            await _unitOfWork.Repository<QuotationHistory>().AddAsync(history);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<QuotationStatistics> GetQuotationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _unitOfWork.Repository<Quotation>()
                .Query()
                .Include(q => q.Customer)
                .Include(q => q.SalesPerson)
                .Where(q => !q.IsDeleted);

            if (fromDate.HasValue)
                query = query.Where(q => q.QuotationDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(q => q.QuotationDate.Date <= toDate.Value.Date);

            var quotationsList = await query.ToListAsync();

            var stats = new QuotationStatistics
            {
                TotalQuotations = quotationsList.Count(),
                DraftCount = quotationsList.Count(q => q.Status == QuotationStatus.Draft),
                SentCount = quotationsList.Count(q => q.Status == QuotationStatus.Sent),
                ViewedCount = quotationsList.Count(q => q.Status == QuotationStatus.Viewed),
                NegotiatingCount = quotationsList.Count(q => q.Status == QuotationStatus.Negotiating),
                AcceptedCount = quotationsList.Count(q => q.Status == QuotationStatus.Accepted),
                RejectedCount = quotationsList.Count(q => q.Status == QuotationStatus.Rejected),
                ExpiredCount = quotationsList.Count(q => q.Status == QuotationStatus.Expired),
                ConvertedCount = quotationsList.Count(q => q.Status == QuotationStatus.Converted),
                CancelledCount = quotationsList.Count(q => q.Status == QuotationStatus.Cancelled),
                TotalValue = quotationsList.Sum(q => q.TotalAmount),
                AcceptedValue = quotationsList.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                ConvertedValue = quotationsList.Where(q => q.Status == QuotationStatus.Converted).Sum(q => q.TotalAmount),
                RejectedValue = quotationsList.Where(q => q.Status == QuotationStatus.Rejected).Sum(q => q.TotalAmount),
                AverageQuotationValue = quotationsList.Any() ? quotationsList.Average(q => q.TotalAmount) : 0,
                StandardQuotationsCount = quotationsList.Count(q => q.Type == QuotationType.Standard),
                ManualQuotationsCount = quotationsList.Count(q => q.Type == QuotationType.Manual),
                StandardQuotationsValue = quotationsList.Where(q => q.Type == QuotationType.Standard).Sum(q => q.TotalAmount),
                ManualQuotationsValue = quotationsList.Where(q => q.Type == QuotationType.Manual).Sum(q => q.TotalAmount)
            };

            stats.MedianQuotationValue = CalculateMedian(quotationsList.Select(q => q.TotalAmount).ToList());
            stats.ConversionRate = stats.AcceptedCount > 0 ? Math.Round((double)stats.ConvertedCount / stats.AcceptedCount * 100, 2) : 0;
            stats.AcceptanceRate = stats.SentCount > 0 ? Math.Round((double)stats.AcceptedCount / stats.SentCount * 100, 2) : 0;
            stats.RejectionRate = stats.SentCount > 0 ? Math.Round((double)stats.RejectedCount / stats.SentCount * 100, 2) : 0;

            var respondedQuotations = quotationsList
                .Where(q => q.SentDate.HasValue &&
                           (q.AcceptedDate.HasValue || q.RejectedDate.HasValue))
                .ToList();

            if (respondedQuotations.Any())
            {
                var totalHours = respondedQuotations.Sum(q =>
                {
                    var responseDate = q.AcceptedDate ?? q.RejectedDate ?? DateTime.UtcNow;
                    return (responseDate - q.SentDate!.Value).TotalHours;
                });
                stats.AverageResponseTimeHours = Math.Round(totalHours / respondedQuotations.Count, 1);
            }

            stats.MonthlyQuotations = quotationsList
                .GroupBy(q => q.QuotationDate.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Count());

            stats.MonthlyValues = quotationsList
                .GroupBy(q => q.QuotationDate.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Sum(q => q.TotalAmount));

            stats.ExpiredActiveCount = quotationsList.Count(q =>
                q.ValidUntil.Date < DateTime.UtcNow.Date &&
                q.Status != QuotationStatus.Expired &&
                q.Status != QuotationStatus.Converted &&
                q.Status != QuotationStatus.Rejected &&
                q.Status != QuotationStatus.Cancelled);

            stats.TopCustomers = quotationsList
                .Where(q => q.CustomerId > 0 && q.Customer != null)
                .GroupBy(q => new { q.CustomerId, q.Customer!.FullName })
                .Select(g => new CustomerStatistic
                {
                    CustomerId = g.Key.CustomerId,
                    CustomerName = g.Key.FullName ?? $"Customer {g.Key.CustomerId}",
                    QuotationsCount = g.Count(),
                    TotalValue = g.Sum(q => q.TotalAmount),
                    ConvertedValue = g.Where(q => q.Status == QuotationStatus.Converted).Sum(q => q.TotalAmount),
                    ConversionRate = g.Count() > 0 ? Math.Round((double)g.Count(q => q.Status == QuotationStatus.Converted) / g.Count() * 100, 2) : 0
                })
                .OrderByDescending(c => c.TotalValue)
                .Take(5)
                .ToList();

            stats.TopSalesPersons = quotationsList
                .Where(q => q.SalesPersonId.HasValue && q.SalesPerson != null)
                .GroupBy(q => new { q.SalesPersonId.Value, q.SalesPerson!.FullName })
                .Select(g => new SalesPersonStatistic
                {
                    SalesPersonId = g.Key.Value,
                    SalesPersonName = g.Key.FullName ?? $"Sales Person {g.Key.Value}",
                    QuotationsCount = g.Count(),
                    TotalValue = g.Sum(q => q.TotalAmount),
                    AcceptedValue = g.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                    ConversionRate = g.Count() > 0 ? Math.Round((double)g.Count(q => q.Status == QuotationStatus.Converted) / g.Count() * 100, 2) : 0
                })
                .OrderByDescending(s => s.TotalValue)
                .Take(5)
                .ToList();

            if (stats.TotalQuotations > 0)
            {
                stats.StatusPercentages = new Dictionary<string, double>
                {
                    { "Draft", Math.Round((double)stats.DraftCount / stats.TotalQuotations * 100, 1) },
                    { "Sent", Math.Round((double)stats.SentCount / stats.TotalQuotations * 100, 1) },
                    { "Viewed", Math.Round((double)stats.ViewedCount / stats.TotalQuotations * 100, 1) },
                    { "Negotiating", Math.Round((double)stats.NegotiatingCount / stats.TotalQuotations * 100, 1) },
                    { "Accepted", Math.Round((double)stats.AcceptedCount / stats.TotalQuotations * 100, 1) },
                    { "Rejected", Math.Round((double)stats.RejectedCount / stats.TotalQuotations * 100, 1) },
                    { "Expired", Math.Round((double)stats.ExpiredCount / stats.TotalQuotations * 100, 1) },
                    { "Converted", Math.Round((double)stats.ConvertedCount / stats.TotalQuotations * 100, 1) },
                    { "Cancelled", Math.Round((double)stats.CancelledCount / stats.TotalQuotations * 100, 1) }
                };
            }

            return stats;
        }

        private decimal CalculateMedian(List<decimal> numbers)
        {
            if (numbers == null || !numbers.Any())
                return 0;

            var sorted = numbers.OrderBy(n => n).ToList();
            int count = sorted.Count;

            if (count % 2 == 0)
                return (sorted[count / 2 - 1] + sorted[count / 2]) / 2;
            else
                return sorted[count / 2];
        }

        public async Task<byte[]> ExportQuotationsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var quotations = await GetAllQuotationsAsync(fromDate, toDate);
            var csv = new StringBuilder();
            csv.AppendLine("Quotation Number,Date,Valid Until,Customer,Sales Person,Type,Status,Total Amount");

            foreach (var q in quotations)
            {
                csv.AppendLine($"\"{q.QuotationNumber}\",\"{q.QuotationDate:yyyy-MM-dd HH:mm}\",\"{q.ValidUntil:yyyy-MM-dd}\",\"{q.CustomerName}\",\"{q.SalesPersonName}\",\"{q.Type}\",\"{q.Status}\",{q.TotalAmount}");
            }
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<byte[]> GenerateQuotationPdfAsync(int quotationId)
        {
            var quotation = await GetQuotationByIdAsync(quotationId);
            if (quotation == null)
                throw new Exception("Quotation not found");

            var html = GenerateQuotationHtml(quotation);
            return Encoding.UTF8.GetBytes(html);
        }

        private string GenerateQuotationHtml(Quotation quotation)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Quotation</title><style>");
            sb.AppendLine("body{font-family:Arial;margin:40px}.header{text-align:center;margin-bottom:30px}");
            sb.AppendLine(".company-name{font-size:24px;font-weight:bold}.quotation-title{font-size:20px;margin:10px 0}");
            sb.AppendLine(".info-table{width:100%;margin-bottom:20px;border-collapse:collapse}.info-table td{padding:8px;border:1px solid #ddd}");
            sb.AppendLine(".items-table{width:100%;border-collapse:collapse;margin:20px 0}.items-table th,.items-table td{border:1px solid #ddd;padding:10px;text-align:left}");
            sb.AppendLine(".items-table th{background:#f5f5f5}.totals{text-align:right;margin-top:20px}.footer{margin-top:50px;font-size:12px;text-align:center;color:#666}");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<div class='header'><div class='company-name'>DebugOman</div><div class='quotation-title'>QUOTATION</div></div>");
            sb.AppendLine("<table class='info-table'>");
            sb.AppendLine($"<tr><td style='width:50%'><strong>Quotation Number:</strong><br>{quotation.QuotationNumber}</td><td><strong>Date:</strong><br>{quotation.QuotationDate:yyyy-MM-dd}</td></tr>");
            sb.AppendLine($"<tr><td><strong>Valid Until:</strong><br>{quotation.ValidUntil:yyyy-MM-dd}</td><td><strong>Status:</strong><br>{quotation.Status}</td></tr>");
            sb.AppendLine($"<tr><td><strong>Customer:</strong><br>{quotation.Customer?.FullName ?? "N/A"}</td><td><strong>Sales Person:</strong><br>{quotation.SalesPerson?.FullName ?? "N/A"}</td></tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("<table class='items-table'><thead><tr><th>#</th><th>Product</th><th>SKU</th><th>Qty</th><th>Unit Price</th><th>Discount</th><th>Total</th></tr></thead><tbody>");
            int index = 1;
            foreach (var item in quotation.Items)
            {
                sb.AppendLine($"<tr><td>{index++}</td><td>{item.ProductName}</td><td>{item.ProductSku}</td><td>{item.Quantity}</td><td>{item.UnitPrice:F3} OMR</td><td>{item.DiscountPerUnit:F3} OMR</td><td>{item.TotalPrice:F3} OMR</td></tr>");
            }
            sb.AppendLine("</tbody></table>");

            sb.AppendLine("<div class='totals'>");
            sb.AppendLine($"<p><strong>Subtotal:</strong> {quotation.Subtotal:F3} OMR</p>");
            sb.AppendLine($"<p><strong>Discount:</strong> {quotation.DiscountAmount:F3} OMR</p>");
            sb.AppendLine($"<p><strong>Tax ({quotation.TaxRate}%):</strong> {quotation.TaxAmount:F3} OMR</p>");
            sb.AppendLine($"<p><strong>Shipping:</strong> {quotation.ShippingCost:F3} OMR</p>");
            sb.AppendLine($"<p><strong style='font-size:16px;'>Total Amount: {quotation.TotalAmount:F3} OMR</strong></p>");
            sb.AppendLine("</div>");

            if (!string.IsNullOrEmpty(quotation.TermsAndConditions))
                sb.AppendLine($"<div style='margin-top:30px;'><strong>Terms & Conditions:</strong><p>{quotation.TermsAndConditions}</p></div>");

            sb.AppendLine("<div class='footer'><p>Thank you for your business!</p></div></body></html>");
            return sb.ToString();
        }

        private async Task<string> GenerateQuotationNumberAsync()
        {
            var today = DateTime.Now.ToString("yyyyMMdd");

            var lastQuotation = await _unitOfWork.Repository<Quotation>()
                .Query()
                .Where(q => !q.IsDeleted && q.QuotationNumber.StartsWith($"QT-{today}"))
                .OrderByDescending(q => q.Id)
                .FirstOrDefaultAsync();

            if (lastQuotation == null)
                return $"QT-{today}-0001";

            var parts = lastQuotation.QuotationNumber.Split('-');
            if (parts.Length == 3 && parts[1] == today && int.TryParse(parts[2], out int num))
                return $"QT-{today}-{(num + 1):D4}";

            return $"QT-{today}-0001";
        }

        private bool IsValidStatusTransition(QuotationStatus from, QuotationStatus to)
        {
            var allowedTransitions = new Dictionary<QuotationStatus, List<QuotationStatus>>
            {
                { QuotationStatus.Draft, new List<QuotationStatus> { QuotationStatus.Sent, QuotationStatus.Cancelled } },
                { QuotationStatus.Sent, new List<QuotationStatus> { QuotationStatus.Viewed, QuotationStatus.Negotiating, QuotationStatus.Accepted, QuotationStatus.Rejected, QuotationStatus.Expired, QuotationStatus.Cancelled } },
                { QuotationStatus.Viewed, new List<QuotationStatus> { QuotationStatus.Negotiating, QuotationStatus.Accepted, QuotationStatus.Rejected, QuotationStatus.Expired, QuotationStatus.Cancelled } },
                { QuotationStatus.Negotiating, new List<QuotationStatus> { QuotationStatus.Sent, QuotationStatus.Accepted, QuotationStatus.Rejected, QuotationStatus.Cancelled } },
                { QuotationStatus.Accepted, new List<QuotationStatus> { QuotationStatus.Converted, QuotationStatus.Expired, QuotationStatus.Cancelled } },
                { QuotationStatus.Rejected, new List<QuotationStatus>() },
                { QuotationStatus.Expired, new List<QuotationStatus>() },
                { QuotationStatus.Converted, new List<QuotationStatus>() },
                { QuotationStatus.Cancelled, new List<QuotationStatus>() }
            };
            return allowedTransitions.ContainsKey(from) && allowedTransitions[from].Contains(to);
        }

        public async Task<IEnumerable<Quotation>> GetAllQuotationsCanBeConvertedToOrderAsync()
        {
            var now = DateTime.UtcNow;

            var quotations = await _unitOfWork.Repository<Quotation>()
                .Query()
                .Where(q => q.Status == QuotationStatus.Accepted &&
                           q.ValidUntil >= now &&
                           !q.IsDeleted)
                .Include(q => q.Items)
                .ToListAsync();

            return quotations;
        }
    }
}