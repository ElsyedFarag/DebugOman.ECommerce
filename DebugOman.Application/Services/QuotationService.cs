// DebugOman.Application/Services/QuotationService.cs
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
        private readonly IRepository<Quotation> _quotationRepository;
        private readonly IRepository<QuotationItem> _quotationItemRepository;
        private readonly IRepository<QuotationHistory> _historyRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<Employee> _employeeRepository;
        private readonly IOrderService _orderService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;

        public QuotationService(
            IRepository<Quotation> quotationRepository,
            IRepository<QuotationItem> quotationItemRepository,
            IRepository<QuotationHistory> historyRepository,
            IRepository<Product> productRepository,
            IRepository<Customer> customerRepository,
            IRepository<Employee> employeeRepository,
            IOrderService orderService,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService)
        {
            _quotationRepository = quotationRepository;
            _quotationItemRepository = quotationItemRepository;
            _historyRepository = historyRepository;
            _productRepository = productRepository;
            _customerRepository = customerRepository;
            _employeeRepository = employeeRepository;
            _orderService = orderService;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
        }

        public async Task<Quotation?> GetQuotationByIdAsync(int id)
        {
            return await _quotationRepository.FirstOrDefaultAsync(
                predicate: q => q.Id == id && !q.IsDeleted,
                include: q => q
                    .Include(x => x.Customer)
                    .Include(x => x.SalesPerson)
                    .Include(x => x.Items)
                        .ThenInclude(i => i.Product)
                    .Include(x => x.Histories),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Quotation>> GetAllQuotationsAsync(DateTime? fromDate = null, DateTime? toDate = null, QuotationStatus? status = null)
        {
            var query = await _quotationRepository.GetAllAsync(
                predicate: q => !q.IsDeleted,
                include: q => q
                    .Include(x => x.Customer)
                    .Include(x => x.SalesPerson),
                asNoTracking: true);

            var result = query.AsQueryable();

            if (fromDate.HasValue)
                result = result.Where(q => q.QuotationDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                result = result.Where(q => q.QuotationDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                result = result.Where(q => q.Status == status.Value);

            return result.OrderByDescending(q => q.QuotationDate).ToList();
        }

        // ========================
        // CREATE QUOTATION - الكود المصحح نهائياً
        // ========================
        public async Task<Quotation> CreateQuotationAsync(Quotation quotation, List<QuotationItem> items)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                // Generate quotation number
                quotation.QuotationNumber = await GenerateQuotationNumberAsync();
                quotation.CreatedAt = DateTime.UtcNow;
                quotation.Status = QuotationStatus.Draft;

                // ✅ مهم جداً: لا تقم بتعيين Id إطلاقاً
                // EF Core سيتعامل مع Id كـ Identity تلقائياً

                // Validate customer exists
                var customer = await _customerRepository.GetByIdAsync(quotation.CustomerId);
                if (customer == null)
                    throw new Exception("Customer not found");

                // Process items
                var processedItems = new List<QuotationItem>();

                foreach (var item in items)
                {
                    var newItem = new QuotationItem();  // ✅ إنشاء كائن جديد بدون Id

                    if (quotation.Type == QuotationType.Standard && item.ProductId.HasValue && item.ProductId > 0)
                    {
                        var product = await _productRepository.GetByIdAsync(item.ProductId.Value);
                        if (product != null)
                        {
                            newItem.ProductId = product.Id;
                            newItem.ProductName = product.Name;
                            newItem.ProductSku = product.Sku;
                            newItem.ProductDescription = product.LongDescription;
                            newItem.UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : product.Price;
                        }
                        else
                        {
                            newItem.ProductName = item.ProductName;
                            newItem.UnitPrice = item.UnitPrice;
                        }
                    }
                    else
                    {
                        newItem.ProductName = item.ProductName;
                        newItem.ProductSku = item.ProductSku;
                        newItem.ProductDescription = item.ProductDescription;
                        newItem.UnitPrice = item.UnitPrice;
                    }

                    newItem.ProductId = item.ProductId > 0 ? item.ProductId : null;
                    newItem.Quantity = item.Quantity;
                    newItem.DiscountPerUnit = item.DiscountPerUnit;
                    newItem.LineDiscountPercentage = item.LineDiscountPercentage;
                    newItem.Notes = item.Notes;
                    newItem.CreatedAt = DateTime.UtcNow;

                    processedItems.Add(newItem);
                }

                // Save Quotation FIRST (EF Core will generate Id)
                await _quotationRepository.AddAsync(quotation);
                await _unitOfWork.SaveChangesAsync();  // ✅ الآن أصبح Id موجوداً

                // Add items with the generated QuotationId
                foreach (var item in processedItems)
                {
                    item.QuotationId = quotation.Id;  // ✅ استخدام الـ Id الذي تم توليده
                    await _quotationItemRepository.AddAsync(item);
                }

                await _unitOfWork.SaveChangesAsync();

                // Recalculate totals after items are saved
                quotation.Items = processedItems;
                quotation.CalculateTotals();
                _quotationRepository.Update(quotation);
                await _unitOfWork.SaveChangesAsync();

                // Add history entry
                await AddHistoryAsync(quotation.Id, QuotationStatus.Draft, QuotationStatus.Draft,
                    "Quotation created", quotation.CreatedBy ?? "System");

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

        public async Task<Quotation> CreateQuotationFromViewModelAsync(CreateQuotationViewModel viewModel)
        {
            var quotation = new Quotation
            {
                // ✅ لا تكتب Id هنا - EF Core سيتولى الأمر
                Type = viewModel.Type,
                CustomerId = viewModel.CustomerId,
                SalesPersonId = viewModel.SalesPersonId,
                QuotationDate = viewModel.QuotationDate,
                ValidUntil = viewModel.ValidUntil,
                DiscountPercentage = viewModel.DiscountPercentage,
                TaxRate = viewModel.TaxRate,
                ShippingCost = viewModel.ShippingCost,
                CustomerNotes = viewModel.CustomerNotes,
                InternalNotes = viewModel.InternalNotes,
                TermsAndConditions = viewModel.TermsAndConditions,
                PaymentTerms = viewModel.PaymentTerms,
                DeliveryTerms = viewModel.DeliveryTerms,
                DeliveryAddress = viewModel.DeliveryAddress,
                CreatedBy = viewModel.CreatedBy ?? "System"
            };

            var items = viewModel.Items.Select(item => new QuotationItem
            {
                // ✅ لا تكتب Id هنا
                ProductId = item.ProductId > 0 ? item.ProductId : null,
                ProductName = item.ProductName,
                ProductSku = item.ProductSku,
                ProductDescription = item.ProductDescription,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountPerUnit = item.DiscountPerUnit,
                LineDiscountPercentage = item.LineDiscountPercentage,
                Notes = item.Notes
            }).ToList();

            return await CreateQuotationAsync(quotation, items);
        }

        public async Task UpdateQuotationAsync(Quotation quotation)
        {
            var existing = await _quotationRepository.FirstOrDefaultAsync(
                predicate: q => q.Id == quotation.Id && !q.IsDeleted,
                include: q => q.Include(x => x.Items),
                asNoTracking: false);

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

            _quotationRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> DeleteQuotationAsync(int id)
        {
            var quotation = await _quotationRepository.GetByIdAsync(id);
            if (quotation == null)
                return false;

            _quotationRepository.Delete(quotation);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteQuotationAsync(int id)
        {
            var quotation = await _quotationRepository.GetByIdAsync(id);
            if (quotation == null)
                return false;

            quotation.IsDeleted = true;
            quotation.DeletedAt = DateTime.UtcNow;
            quotation.UpdatedAt = DateTime.UtcNow;

            _quotationRepository.Update(quotation);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<QuotationItem>> GetQuotationItemsAsync(int quotationId)
        {
            return await _quotationItemRepository.GetAllAsync(
                predicate: i => i.QuotationId == quotationId,
                include: q => q.Include(i => i.Product),
                asNoTracking: true);
        }

        public async Task<QuotationItem> AddQuotationItemAsync(int quotationId, QuotationItem item)
        {
            var quotation = await _quotationRepository.FirstOrDefaultAsync(
                predicate: q => q.Id == quotationId && !q.IsDeleted,
                include: q => q.Include(x => x.Items),
                asNoTracking: false);

            if (quotation == null)
                throw new Exception("Quotation not found");

            if (quotation.Status != QuotationStatus.Draft)
                throw new Exception($"Cannot modify quotation with status: {quotation.Status}");

            var newItem = new QuotationItem
            {
                QuotationId = quotationId,
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                ProductSku = item.ProductSku,
                ProductDescription = item.ProductDescription,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountPerUnit = item.DiscountPerUnit,
                LineDiscountPercentage = item.LineDiscountPercentage,
                Notes = item.Notes,
                CreatedAt = DateTime.UtcNow
            };

            await _quotationItemRepository.AddAsync(newItem);
            await _unitOfWork.SaveChangesAsync();
            await RecalculateQuotationTotalAsync(quotationId);

            return newItem;
        }

        public async Task<bool> RemoveQuotationItemAsync(int itemId)
        {
            var item = await _quotationItemRepository.FirstOrDefaultAsync(
                predicate: i => i.Id == itemId,
                include: q => q.Include(i => i.Quotation),
                asNoTracking: false);

            if (item == null)
                return false;

            var quotation = item.Quotation;
            if (quotation != null && quotation.Status != QuotationStatus.Draft)
                throw new Exception($"Cannot modify quotation with status: {quotation?.Status}");

            _quotationItemRepository.Delete(item);
            await _unitOfWork.SaveChangesAsync();

            if (quotation != null)
                await RecalculateQuotationTotalAsync(quotation.Id);

            return true;
        }

        public async Task<bool> UpdateQuotationItemAsync(QuotationItem item)
        {
            var existing = await _quotationItemRepository.GetByIdAsync(item.Id);
            if (existing == null)
                return false;

            var quotation = await GetQuotationByIdAsync(existing.QuotationId);
            if (quotation != null && quotation.Status != QuotationStatus.Draft)
                throw new Exception($"Cannot modify quotation with status: {quotation.Status}");

            existing.Quantity = item.Quantity;
            existing.UnitPrice = item.UnitPrice;
            existing.DiscountPerUnit = item.DiscountPerUnit;
            existing.LineDiscountPercentage = item.LineDiscountPercentage;
            existing.Notes = item.Notes;
            existing.UpdatedAt = DateTime.UtcNow;

            _quotationItemRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
            await RecalculateQuotationTotalAsync(existing.QuotationId);

            return true;
        }

        public async Task<Quotation> UpdateQuotationStatusAsync(int quotationId, QuotationStatus status, string? note = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var quotation = await _quotationRepository.FirstOrDefaultAsync(
                    predicate: q => q.Id == quotationId && !q.IsDeleted,
                    include: q => q.Include(x => x.Items),
                    asNoTracking: false);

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

                _quotationRepository.Update(quotation);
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

                var order = new Order
                {
                    Source = OrderSource.Online,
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
                    PaymentStatus = PaymentStatus.Pending
                };

                var orderLines = new List<OrderLine>();
                foreach (var item in quotation.Items)
                {
                    orderLines.Add(new OrderLine
                    {
                        ProductId = item.ProductId ?? 0,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice - item.DiscountPerUnit,
                        TotalPrice = item.TotalPrice,
                        ProductNameSnapshot = item.ProductName
                    });
                }

                var createdOrder = await _orderService.CreateOrderAsync(new Web.Areas.Admin.ViewModels.Orders.CreateOrderViewModel());

                quotation.Status = QuotationStatus.Converted;
                quotation.UpdatedAt = DateTime.UtcNow;
                _quotationRepository.Update(quotation);
                await _unitOfWork.SaveChangesAsync();

                await AddHistoryAsync(quotationId, QuotationStatus.Accepted, QuotationStatus.Converted,
                    $"Converted to Order: {createdOrder.OrderNumber}", "System");

                await transaction.CommitAsync();
                return new Order();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public bool IsQuotationValid(Quotation quotation) => quotation.IsValid();

        public async Task<decimal> CalculateQuotationTotalAsync(int quotationId)
        {
            var items = await GetQuotationItemsAsync(quotationId);
            return items.Sum(i => i.TotalPrice);
        }

        private async Task RecalculateQuotationTotalAsync(int quotationId)
        {
            var quotation = await _quotationRepository.FirstOrDefaultAsync(
                predicate: q => q.Id == quotationId,
                include: q => q.Include(x => x.Items),
                asNoTracking: false);

            if (quotation == null) return;

            quotation.CalculateTotals();
            quotation.UpdatedAt = DateTime.UtcNow;

            _quotationRepository.Update(quotation);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<QuotationHistory>> GetQuotationHistoryAsync(int quotationId)
        {
            return await _historyRepository.GetAllAsync(
                predicate: h => h.QuotationId == quotationId,
                orderBy: q => q.OrderByDescending(h => h.ChangedAt),
                asNoTracking: true);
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
            await _historyRepository.AddAsync(history);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<QuotationStatistics> GetQuotationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            // تحسين الأداء: استخدام AsNoTracking و Select فقط للحقول المطلوبة
            var query = await _quotationRepository.GetAllAsync(
                predicate: q => !q.IsDeleted,
                include: null, // تجنب Include لتحسين الأداء
                asNoTracking: true);

            var quotationsQuery = query.AsQueryable();

            if (fromDate.HasValue)
                quotationsQuery = quotationsQuery.Where(q => q.QuotationDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                quotationsQuery = quotationsQuery.Where(q => q.QuotationDate.Date <= toDate.Value.Date);

            var quotationsList = quotationsQuery.ToList();

            // استخدام LINQ مرة واحدة بدلاً من عدة مرات
            var stats = new QuotationStatistics
            {
                TotalQuotations = quotationsList.Count,

                // جميع حالات عروض الأسعار
                DraftCount = quotationsList.Count(q => q.Status == QuotationStatus.Draft),
                SentCount = quotationsList.Count(q => q.Status == QuotationStatus.Sent),
                ViewedCount = quotationsList.Count(q => q.Status == QuotationStatus.Viewed),
                NegotiatingCount = quotationsList.Count(q => q.Status == QuotationStatus.Negotiating),
                AcceptedCount = quotationsList.Count(q => q.Status == QuotationStatus.Accepted),
                RejectedCount = quotationsList.Count(q => q.Status == QuotationStatus.Rejected),
                ExpiredCount = quotationsList.Count(q => q.Status == QuotationStatus.Expired),
                ConvertedCount = quotationsList.Count(q => q.Status == QuotationStatus.Converted),
                CancelledCount = quotationsList.Count(q => q.Status == QuotationStatus.Cancelled),

                // القيم المالية
                TotalValue = quotationsList.Sum(q => q.TotalAmount),
                AcceptedValue = quotationsList.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                ConvertedValue = quotationsList.Where(q => q.Status == QuotationStatus.Converted).Sum(q => q.TotalAmount),
                RejectedValue = quotationsList.Where(q => q.Status == QuotationStatus.Rejected).Sum(q => q.TotalAmount),

                // مقاييس إضافية
                AverageQuotationValue = quotationsList.Any() ? quotationsList.Average(q => q.TotalAmount) : 0,
                MedianQuotationValue = CalculateMedian(quotationsList.Select(q => q.TotalAmount).ToList()),
            };

            // نسبة التحويل (Converted / Accepted)
            stats.ConversionRate = stats.AcceptedCount > 0
                ? Math.Round((double)stats.ConvertedCount / stats.AcceptedCount * 100, 2)
                : 0;

            // نسبة القبول (Accepted / Sent)
            stats.AcceptanceRate = stats.SentCount > 0
                ? Math.Round((double)stats.AcceptedCount / stats.SentCount * 100, 2)
                : 0;

            // نسبة الرفض (Rejected / Sent)
            stats.RejectionRate = stats.SentCount > 0
                ? Math.Round((double)stats.RejectedCount / stats.SentCount * 100, 2)
                : 0;

            // وقت الاستجابة المتوسط (من الإرسال إلى القبول أو الرفض)
            var respondedQuotations = quotationsList
                .Where(q => q.SentDate.HasValue &&
                           (q.AcceptedDate.HasValue ||
                            q.RejectedDate.HasValue ||
                            q.Status == QuotationStatus.Rejected))
                .ToList();

            if (respondedQuotations.Any())
            {
                var totalHours = respondedQuotations.Sum(q =>
                {
                    var responseDate = q.AcceptedDate ?? q.RejectedDate ?? q.UpdatedAt ?? DateTime.UtcNow;
                    var sentDate = q.SentDate!.Value;
                    var hours = (responseDate - sentDate).TotalHours;
                    return hours > 0 ? hours : 0; // تجنب القيم السالبة
                });
                stats.AverageResponseTimeHours = Math.Round(totalHours / respondedQuotations.Count, 1);

                // أسرع وأبطأ وقت استجابة
                var responseTimes = respondedQuotations.Select(q =>
                {
                    var responseDate = q.AcceptedDate ?? q.RejectedDate ?? q.UpdatedAt ?? DateTime.UtcNow;
                    return (responseDate - q.SentDate!.Value).TotalHours;
                }).Where(t => t > 0).ToList();

                if (responseTimes.Any())
                {
                    stats.FastestResponseHours = Math.Round(responseTimes.Min(), 1);
                    stats.SlowestResponseHours = Math.Round(responseTimes.Max(), 1);
                }
            }

            // إحصائيات شهرية
            stats.MonthlyQuotations = quotationsList
                .GroupBy(q => q.QuotationDate.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Count());

            // إحصائيات شهرية للقيم المالية
            stats.MonthlyValues = quotationsList
                .GroupBy(q => q.QuotationDate.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Sum(q => q.TotalAmount));

            // عروض الأسعار المنتهية الصلاحية ( ValidUntil < Today )
            var today = DateTime.UtcNow.Date;
            stats.ExpiredActiveCount = quotationsList.Count(q =>
                q.ValidUntil.Date < today &&
                q.Status != QuotationStatus.Expired &&
                q.Status != QuotationStatus.Converted &&
                q.Status != QuotationStatus.Rejected &&
                q.Status != QuotationStatus.Cancelled);

            // تحليل حسب نوع عرض السعر
            stats.StandardQuotationsCount = quotationsList.Count(q => q.Type == QuotationType.Standard);
            stats.ManualQuotationsCount = quotationsList.Count(q => q.Type == QuotationType.Manual);
            stats.StandardQuotationsValue = quotationsList.Where(q => q.Type == QuotationType.Standard).Sum(q => q.TotalAmount);
            stats.ManualQuotationsValue = quotationsList.Where(q => q.Type == QuotationType.Manual).Sum(q => q.TotalAmount);

            // أفضل 5 عملاء حسب قيمة عروض الأسعار
            stats.TopCustomers = quotationsList
                .Where(q => q.CustomerId > 0 && q.Customer != null)
                .GroupBy(q => new { q.CustomerId, q.Customer.FullName })
                .Select(g => new CustomerStatistic
                {
                    CustomerId = g.Key.CustomerId,
                    CustomerName = g.Key.FullName ?? $"Customer {g.Key.CustomerId}",
                    QuotationsCount = g.Count(),
                    TotalValue = g.Sum(q => q.TotalAmount),
                    ConvertedValue = g.Where(q => q.Status == QuotationStatus.Converted).Sum(q => q.TotalAmount)
                })
                .OrderByDescending(c => c.TotalValue)
                .Take(5)
                .ToList();

            // أفضل 5 مندوبي مبيعات
            stats.TopSalesPersons = quotationsList
                .Where(q => q.SalesPersonId.HasValue && q.SalesPerson != null)
                .GroupBy(q => new { q.SalesPersonId.Value, q.SalesPerson.FullName })
                .Select(g => new SalesPersonStatistic
                {
                    SalesPersonId = g.Key.Value,
                    SalesPersonName = g.Key.FullName ?? $"Sales Person {g.Key.Value}",
                    QuotationsCount = g.Count(),
                    TotalValue = g.Sum(q => q.TotalAmount),
                    AcceptedValue = g.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                    ConversionRate = g.Count(q => q.Status == QuotationStatus.Converted) > 0
                        ? Math.Round((double)g.Count(q => q.Status == QuotationStatus.Converted) / g.Count() * 100, 2)
                        : 0
                })
                .OrderByDescending(s => s.TotalValue)
                .Take(5)
                .ToList();

            // توزيع الحالات بالنسبة المئوية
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

        // دالة مساعدة لحساب الوسيط (Median)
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
            csv.AppendLine("Quotation Number,Date,Valid Until,Customer,Sales Person,Type,Status,Subtotal,Discount,Tax,Shipping,Total Amount");

            foreach (var q in quotations)
            {
                csv.AppendLine($"\"{q.QuotationNumber}\",\"{q.QuotationDate:yyyy-MM-dd HH:mm}\",\"{q.ValidUntil:yyyy-MM-dd}\",\"{q.Customer?.FullName ?? "N/A"}\",\"{q.SalesPerson?.FullName ?? "N/A"}\",\"{q.Type}\",\"{q.Status}\",{q.Subtotal},{q.DiscountAmount},{q.TaxAmount},{q.ShippingCost},{q.TotalAmount}");
            }
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<byte[]> GenerateQuotationPdfAsync(int quotationId)
        {
            var quotation = await GetQuotationByIdAsync(quotationId);
            if (quotation == null)
                throw new Exception("Quotation not found");

            var items = await GetQuotationItemsAsync(quotationId);
            var html = GenerateQuotationHtml(quotation, items.ToList());
            return Encoding.UTF8.GetBytes(html);
        }

        private string GenerateQuotationHtml(Quotation quotation, List<QuotationItem> items)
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
            foreach (var item in items)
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

            var lastQuotation = await _quotationRepository.FirstOrDefaultAsync(
                predicate: q => !q.IsDeleted && q.QuotationNumber.StartsWith($"QT-{today}"),
                 q => q.OrderByDescending(o => o.Id),
                asNoTracking: true);

            if (lastQuotation == null || string.IsNullOrEmpty(lastQuotation.QuotationNumber))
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
                .GetAllAsync(x =>
                    x.Status == QuotationStatus.Accepted &&
                    x.ValidUntil >= now &&
                    !x.IsDeleted
                );

            return quotations;
        }
    }
}