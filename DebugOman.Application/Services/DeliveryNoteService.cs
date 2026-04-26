// DebugOman.Application/Services/DeliveryNoteService.cs
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.DeliveryNotes;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class DeliveryNoteService : IDeliveryNoteService
    {
        private readonly IRepository<DeliveryNote> _deliveryNoteRepository;
        private readonly IRepository<DeliveryNoteItem> _deliveryNoteItemRepository;
        private readonly IRepository<Quotation> _quotationRepository;
        private readonly IRepository<QuotationItem> _quotationItemRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<Employee> _employeeRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;

        public DeliveryNoteService(
            IRepository<DeliveryNote> deliveryNoteRepository,
            IRepository<DeliveryNoteItem> deliveryNoteItemRepository,
            IRepository<Quotation> quotationRepository,
            IRepository<QuotationItem> quotationItemRepository,
            IRepository<Product> productRepository,
            IRepository<Customer> customerRepository,
            IRepository<Employee> employeeRepository,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService)
        {
            _deliveryNoteRepository = deliveryNoteRepository;
            _deliveryNoteItemRepository = deliveryNoteItemRepository;
            _quotationRepository = quotationRepository;
            _quotationItemRepository = quotationItemRepository;
            _productRepository = productRepository;
            _customerRepository = customerRepository;
            _employeeRepository = employeeRepository;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
        }

        public async Task<DeliveryNote?> GetDeliveryNoteByIdAsync(int id)
        {
            return await _deliveryNoteRepository.FirstOrDefaultAsync(
                predicate: dn => dn.Id == id && !dn.IsDeleted,
                include: dn => dn
                    .Include(x => x.Customer)
                    .Include(x => x.PreparedBy)
                    .Include(x => x.Quotation)
                    .Include(x => x.Items)
                        .ThenInclude(i => i.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<DeliveryNote>> GetAllDeliveryNotesAsync(DateTime? fromDate = null, DateTime? toDate = null, DeliveryNoteStatus? status = null)
        {
            var query = await _deliveryNoteRepository.GetAllAsync(
                predicate: dn => !dn.IsDeleted,
                include: dn => dn
                    .Include(x => x.Customer)
                    .Include(x => x.PreparedBy),
                asNoTracking: true);

            var result = query.AsQueryable();

            if (fromDate.HasValue)
                result = result.Where(dn => dn.DeliveryDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                result = result.Where(dn => dn.DeliveryDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                result = result.Where(dn => dn.Status == status.Value);

            return result.OrderByDescending(dn => dn.DeliveryDate).ToList();
        }

        public async Task<DeliveryNote> CreateDeliveryNoteAsync(DeliveryNote deliveryNote, List<DeliveryNoteItem> items)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                // Generate delivery note number
                deliveryNote.DeliveryNoteNumber = await GenerateDeliveryNoteNumberAsync();
                deliveryNote.CreatedAt = DateTime.UtcNow;
                deliveryNote.Status = DeliveryNoteStatus.Pending;

                // Validate customer exists
                var customer = await _customerRepository.GetByIdAsync(deliveryNote.CustomerId);
                if (customer == null)
                    throw new Exception("Customer not found");

                // Process items
                var processedItems = new List<DeliveryNoteItem>();

                foreach (var item in items)
                {
                    var newItem = new DeliveryNoteItem();

                    if (item.ProductId > 0)
                    {
                        var product = await _productRepository.GetByIdAsync(item.ProductId);
                        if (product != null)
                        {
                            newItem.ProductId = product.Id;
                            newItem.ProductName = product.Name;
                            newItem.ProductSku = product.Sku;
                        }
                        else
                        {
                            newItem.ProductName = item.ProductName;
                            newItem.ProductSku = item.ProductSku;
                        }
                    }
                    else
                    {
                        newItem.ProductName = item.ProductName;
                        newItem.ProductSku = item.ProductSku;
                    }

                    newItem.QuantityDelivered = item.QuantityDelivered;
                    newItem.QuantityRemaining = item.QuantityRemaining;
                    newItem.Notes = item.Notes;
                    newItem.CreatedAt = DateTime.UtcNow;

                    processedItems.Add(newItem);
                }

                // Save DeliveryNote FIRST
                await _deliveryNoteRepository.AddAsync(deliveryNote);
                await _unitOfWork.SaveChangesAsync();

                // Add items with the generated DeliveryNoteId
                foreach (var item in processedItems)
                {
                    item.DeliveryNoteId = deliveryNote.Id;
                    await _deliveryNoteItemRepository.AddAsync(item);
                }

                await _unitOfWork.SaveChangesAsync();

                // Update Quotation delivery status if linked
                if (deliveryNote.QuotationId.HasValue)
                {
                    await UpdateQuotationDeliveryStatus(deliveryNote.QuotationId.Value);
                }

                //await _auditLogService.LogAsync("DeliveryNote", deliveryNote.Id, "Create",
                //    $"Delivery Note {deliveryNote.DeliveryNoteNumber} created", deliveryNote.CreatedBy ?? "System");

                await transaction.CommitAsync();

                return deliveryNote;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception($"Failed to create delivery note: {ex.Message}", ex);
            }
        }

        public async Task<DeliveryNote> CreateDeliveryNoteFromQuotationAsync(int quotationId, int preparedById, List<DeliveryNoteItem>? customItems = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var quotation = await _quotationRepository.FirstOrDefaultAsync(
                    predicate: q => q.Id == quotationId && !q.IsDeleted,
                    include: q => q
                        .Include(x => x.Items)
                        .Include(x => x.Customer),
                    asNoTracking: false);

                if (quotation == null)
                    throw new Exception("Quotation not found");

                if (!quotation.CanBeConvertedToOrder())
                    throw new Exception($"Cannot create delivery note from quotation with status: {quotation.Status}");

                var deliveryNote = new DeliveryNote
                {
                    QuotationId = quotation.Id,
                    CustomerId = quotation.CustomerId,
                    PreparedById = preparedById,
                    DeliveryDate = DateTime.UtcNow,
                    ExpectedDeliveryDate = DateTime.UtcNow.AddDays(3),
                    ShippingAddress = quotation.DeliveryAddress,
                    Notes = $"Created from Quotation: {quotation.QuotationNumber}",
                    CreatedBy = "System"
                };

                var items = new List<DeliveryNoteItem>();

                if (customItems != null && customItems.Any())
                {
                    items = customItems;
                }
                else
                {
                    // Use all items from quotation
                    foreach (var quoteItem in quotation.Items)
                    {
                        items.Add(new DeliveryNoteItem
                        {
                            ProductId = quoteItem.ProductId ?? 0,
                            ProductName = quoteItem.ProductName,
                            ProductSku = quoteItem.ProductSku,
                            QuantityDelivered = quoteItem.Quantity,
                            QuantityRemaining = 0,
                            QuotationItemId = quoteItem.Id
                        });
                    }
                }

                var createdDeliveryNote = await CreateDeliveryNoteAsync(deliveryNote, items);

                await transaction.CommitAsync();
                return createdDeliveryNote;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<DeliveryNote> UpdateDeliveryNoteAsync(DeliveryNote deliveryNote)
        {
            var existing = await _deliveryNoteRepository.FirstOrDefaultAsync(
                predicate: dn => dn.Id == deliveryNote.Id && !dn.IsDeleted,
                include: dn => dn.Include(x => x.Items),
                asNoTracking: false);

            if (existing == null)
                throw new Exception("Delivery note not found");

            if (existing.Status != DeliveryNoteStatus.Pending && existing.Status != DeliveryNoteStatus.InTransit)
                throw new Exception($"Cannot modify delivery note with status: {existing.Status}");

            existing.ExpectedDeliveryDate = deliveryNote.ExpectedDeliveryDate;
            existing.ShippingAddress = deliveryNote.ShippingAddress;
            existing.TrackingNumber = deliveryNote.TrackingNumber;
            existing.Carrier = deliveryNote.Carrier;
            existing.Notes = deliveryNote.Notes;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = deliveryNote.UpdatedBy;

            _deliveryNoteRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            //await _auditLogService.LogAsync("DeliveryNote", existing.Id, "Update",
            //    $"Delivery Note {existing.DeliveryNoteNumber} updated", existing.UpdatedBy ?? "System");

            return existing;
        }

        public async Task<DeliveryNote> UpdateDeliveryNoteStatusAsync(int deliveryNoteId, DeliveryNoteStatus status, string? note = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var deliveryNote = await _deliveryNoteRepository.FirstOrDefaultAsync(
                    predicate: dn => dn.Id == deliveryNoteId && !dn.IsDeleted,
                    include: dn => dn.Include(x => x.Items),
                    asNoTracking: false);

                if (deliveryNote == null)
                    throw new Exception("Delivery note not found");

                var oldStatus = deliveryNote.Status;

                if (!IsValidStatusTransition(oldStatus, status))
                    throw new Exception($"Invalid status transition from {oldStatus} to {status}");

                switch (status)
                {
                    case DeliveryNoteStatus.Delivered:
                        deliveryNote.ReceivedAt = DateTime.UtcNow;
                        deliveryNote.IsFullyDelivered = true;
                        break;
                    case DeliveryNoteStatus.PartiallyDelivered:
                        deliveryNote.IsFullyDelivered = false;
                        break;
                }

                deliveryNote.Status = status;
                deliveryNote.UpdatedAt = DateTime.UtcNow;

                _deliveryNoteRepository.Update(deliveryNote);
                await _unitOfWork.SaveChangesAsync();

                // Update quotation if linked
                if (deliveryNote.QuotationId.HasValue)
                {
                    await UpdateQuotationDeliveryStatus(deliveryNote.QuotationId.Value);
                }

                //await _auditLogService.LogAsync("DeliveryNote", deliveryNoteId, "StatusChange",
                //    $"Status changed from {oldStatus} to {status}. Note: {note ?? "N/A"}", "System");

                await transaction.CommitAsync();

                return deliveryNote;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<DeliveryNote> ConfirmDeliveryAsync(int deliveryNoteId, string receivedBy)
        {
            var deliveryNote = await UpdateDeliveryNoteStatusAsync(deliveryNoteId, DeliveryNoteStatus.Delivered,
                $"Confirmed delivery by: {receivedBy}");

            deliveryNote.ReceivedBy = receivedBy;
            await _unitOfWork.SaveChangesAsync();

            return deliveryNote;
        }

        public async Task<bool> DeleteDeliveryNoteAsync(int id)
        {
            var deliveryNote = await _deliveryNoteRepository.GetByIdAsync(id);
            if (deliveryNote == null)
                return false;

            _deliveryNoteRepository.Delete(deliveryNote);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteDeliveryNoteAsync(int id, string deletedBy)
        {
            var deliveryNote = await _deliveryNoteRepository.GetByIdAsync(id);
            if (deliveryNote == null)
                return false;

            deliveryNote.IsDeleted = true;
            deliveryNote.DeletedAt = DateTime.UtcNow;
            deliveryNote.UpdatedBy = deletedBy;

            _deliveryNoteRepository.Update(deliveryNote);
            await _unitOfWork.SaveChangesAsync();

            //await _auditLogService.LogAsync("DeliveryNote", id, "SoftDelete",
            //    $"Delivery Note {deliveryNote.DeliveryNoteNumber} deleted by {deletedBy}", deletedBy);

            return true;
        }

        public async Task<IEnumerable<DeliveryNoteItem>> GetDeliveryNoteItemsAsync(int deliveryNoteId)
        {
            return await _deliveryNoteItemRepository.GetAllAsync(
                predicate: i => i.DeliveryNoteId == deliveryNoteId,
                include: q => q.Include(i => i.Product),
                asNoTracking: true);
        }

        public async Task<bool> CanBeReturnedAsync(int deliveryNoteId)
        {
            var deliveryNote = await GetDeliveryNoteByIdAsync(deliveryNoteId);
            if (deliveryNote == null)
                return false;

            // Can only return delivered or partially delivered notes within 14 days
            return (deliveryNote.Status == DeliveryNoteStatus.Delivered ||
                    deliveryNote.Status == DeliveryNoteStatus.PartiallyDelivered) &&
                   deliveryNote.ReceivedAt.HasValue &&
                   (DateTime.UtcNow - deliveryNote.ReceivedAt.Value).TotalDays <= 14 &&
                   !deliveryNote.IsDeleted;
        }

        public async Task<Dictionary<int, int>> GetPendingDeliveryQuantitiesAsync(int quotationId)
        {
            var deliveredQuantities = new Dictionary<int, int>();

            var deliveryNotes = await _deliveryNoteRepository.GetAllAsync(
                predicate: dn => dn.QuotationId == quotationId && !dn.IsDeleted &&
                                 dn.Status != DeliveryNoteStatus.Cancelled,
                include: dn => dn.Include(x => x.Items),
                asNoTracking: true);

            foreach (var dn in deliveryNotes)
            {
                foreach (var item in dn.Items)
                {
                    if (deliveredQuantities.ContainsKey(item.ProductId))
                        deliveredQuantities[item.ProductId] += item.QuantityDelivered;
                    else
                        deliveredQuantities[item.ProductId] = item.QuantityDelivered;
                }
            }

            return deliveredQuantities;
        }

        public async Task<bool> IsFullyDeliveredAsync(int deliveryNoteId)
        {
            var deliveryNote = await GetDeliveryNoteByIdAsync(deliveryNoteId);
            if (deliveryNote == null || !deliveryNote.Items.Any())
                return false;

            return deliveryNote.Items.All(i => i.QuantityRemaining == 0);
        }

        public async Task<DeliveryNoteStatistics> GetDeliveryNoteStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _deliveryNoteRepository.GetAllAsync(
                predicate: dn => !dn.IsDeleted,
                include: null,
                asNoTracking: true);

            var deliveriesQuery = query.AsQueryable();

            if (fromDate.HasValue)
                deliveriesQuery = deliveriesQuery.Where(dn => dn.DeliveryDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                deliveriesQuery = deliveriesQuery.Where(dn => dn.DeliveryDate.Date <= toDate.Value.Date);

            var deliveriesList = deliveriesQuery.ToList();

            var stats = new DeliveryNoteStatistics
            {
                TotalDeliveryNotes = deliveriesList.Count,
                PendingCount = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.Pending),
                InTransitCount = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.InTransit),
                PartiallyDeliveredCount = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.PartiallyDelivered),
                DeliveredCount = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.Delivered),
                ReturnedCount = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.Returned),
                CancelledCount = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.Cancelled),

                OnTimeDeliveries = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.Delivered &&
                    (!dn.ExpectedDeliveryDate.HasValue || dn.DeliveryDate <= dn.ExpectedDeliveryDate.Value)),

                LateDeliveries = deliveriesList.Count(dn => dn.Status == DeliveryNoteStatus.Delivered &&
                    dn.ExpectedDeliveryDate.HasValue && dn.DeliveryDate > dn.ExpectedDeliveryDate.Value),

                AverageDeliveryTimeHours = deliveriesList
                    .Where(dn => dn.Status == DeliveryNoteStatus.Delivered && dn.CreatedAt != default)
                    .Select(dn => (dn.DeliveryDate - dn.CreatedAt).TotalHours)
                    .DefaultIfEmpty(0)
                    .Average()
            };

            stats.OnTimeDeliveryRate = stats.TotalDeliveryNotes > 0
                ? Math.Round((double)stats.OnTimeDeliveries / stats.TotalDeliveryNotes * 100, 2)
                : 0;

            return stats;
        }

        public async Task<byte[]> ExportDeliveryNotesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var deliveries = await GetAllDeliveryNotesAsync(fromDate, toDate);
            var csv = new StringBuilder();
            csv.AppendLine("Delivery Note Number,Date,Customer,Status,Tracking Number,Carrier,Expected Delivery Date,Received At,Received By,Notes");

            foreach (var dn in deliveries)
            {
                csv.AppendLine($"\"{dn.DeliveryNoteNumber}\",\"{dn.DeliveryDate:yyyy-MM-dd HH:mm}\",\"{dn.Customer?.FullName ?? "N/A"}\",\"{dn.Status}\",\"{dn.TrackingNumber ?? "N/A"}\",\"{dn.Carrier ?? "N/A"}\",\"{dn.ExpectedDeliveryDate:yyyy-MM-dd}\",\"{dn.ReceivedAt:yyyy-MM-dd HH:mm}\",\"{dn.ReceivedBy ?? "N/A"}\",\"{dn.Notes ?? ""}\"");
            }
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        private async Task UpdateQuotationDeliveryStatus(int quotationId)
        {
            var quotation = await _quotationRepository.GetByIdAsync(quotationId);
            if (quotation == null) return;

            var deliveries = await _deliveryNoteRepository.GetAllAsync(
                predicate: dn => dn.QuotationId == quotationId && !dn.IsDeleted,
                asNoTracking: true);

            if (deliveries.Any(d => d.Status == DeliveryNoteStatus.Delivered || d.Status == DeliveryNoteStatus.PartiallyDelivered))
            {
                // Mark quotation as partially or fully delivered if needed
                // This could trigger additional business logic
            }
        }

        private async Task<string> GenerateDeliveryNoteNumberAsync()
        {
            var today = DateTime.Now.ToString("yyyyMMdd");
            var lastDelivery = await _deliveryNoteRepository.FirstOrDefaultAsync(
                predicate: dn => !dn.IsDeleted && dn.DeliveryNoteNumber.StartsWith($"DN-{today}"),
                 q => q.OrderByDescending(o => o.Id),
                asNoTracking: true);

            if (lastDelivery == null || string.IsNullOrEmpty(lastDelivery.DeliveryNoteNumber))
                return $"DN-{today}-0001";

            var parts = lastDelivery.DeliveryNoteNumber.Split('-');
            if (parts.Length == 3 && parts[1] == today && int.TryParse(parts[2], out int num))
                return $"DN-{today}-{(num + 1):D4}";

            return $"DN-{today}-0001";
        }

        private bool IsValidStatusTransition(DeliveryNoteStatus from, DeliveryNoteStatus to)
        {
            var allowedTransitions = new Dictionary<DeliveryNoteStatus, List<DeliveryNoteStatus>>
            {
                { DeliveryNoteStatus.Pending, new List<DeliveryNoteStatus> { DeliveryNoteStatus.InTransit, DeliveryNoteStatus.Cancelled } },
                { DeliveryNoteStatus.InTransit, new List<DeliveryNoteStatus> { DeliveryNoteStatus.PartiallyDelivered, DeliveryNoteStatus.Delivered, DeliveryNoteStatus.Returned, DeliveryNoteStatus.Cancelled } },
                { DeliveryNoteStatus.PartiallyDelivered, new List<DeliveryNoteStatus> { DeliveryNoteStatus.InTransit, DeliveryNoteStatus.Delivered, DeliveryNoteStatus.Returned, DeliveryNoteStatus.Cancelled } },
                { DeliveryNoteStatus.Delivered, new List<DeliveryNoteStatus> { DeliveryNoteStatus.Returned } },
                { DeliveryNoteStatus.Returned, new List<DeliveryNoteStatus>() },
                { DeliveryNoteStatus.Cancelled, new List<DeliveryNoteStatus>() }
            };
            return allowedTransitions.ContainsKey(from) && allowedTransitions[from].Contains(to);
        }
    }
}