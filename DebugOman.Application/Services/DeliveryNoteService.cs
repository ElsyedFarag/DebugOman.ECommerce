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
        private readonly IUnitOfWork _unitOfWork;

        public DeliveryNoteService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<DeliveryNote?> GetDeliveryNoteByIdAsync(int id)
        {
            return await _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Include(dn => dn.Customer)
                .Include(dn => dn.PreparedBy)
                .Include(dn => dn.Quotation)
                .Include(dn => dn.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(dn => dn.Id == id && !dn.IsDeleted);
        }

        public async Task<IEnumerable<DeliveryNote>> GetAllDeliveryNotesAsync(DateTime? fromDate = null, DateTime? toDate = null, DeliveryNoteStatus? status = null)
        {
            var query = _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Include(dn => dn.Customer)
                .Include(dn => dn.PreparedBy)
                .Include(dn => dn.Quotation)
                .Where(dn => !dn.IsDeleted);

            if (fromDate.HasValue)
                query = query.Where(dn => dn.DeliveryDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(dn => dn.DeliveryDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                query = query.Where(dn => dn.Status == status.Value);

            return await query.OrderByDescending(dn => dn.DeliveryDate).ToListAsync();
        }

        public async Task<DeliveryNote> CreateDeliveryNoteAsync(DeliveryNote deliveryNote, List<DeliveryNoteItem> items)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                deliveryNote.DeliveryNoteNumber = await GenerateDeliveryNoteNumberAsync();
                deliveryNote.CreatedAt = DateTime.UtcNow;
                deliveryNote.Status = DeliveryNoteStatus.Pending;

                var customer = await _unitOfWork.Repository<Customer>().GetByIdAsync(deliveryNote.CustomerId);
                if (customer == null)
                    throw new Exception("Customer not found");

                var processedItems = new List<DeliveryNoteItem>();

                foreach (var item in items)
                {
                    var newItem = new DeliveryNoteItem();

                    if (item.ProductId > 0)
                    {
                        var product = await _unitOfWork.Repository<Product>().GetByIdAsync(item.ProductId);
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
                    newItem.QuotationItemId = item.QuotationItemId;
                    newItem.CreatedAt = DateTime.UtcNow;

                    processedItems.Add(newItem);
                }

                await _unitOfWork.Repository<DeliveryNote>().AddAsync(deliveryNote);
                await _unitOfWork.SaveChangesAsync();

                foreach (var item in processedItems)
                {
                    item.DeliveryNoteId = deliveryNote.Id;
                    await _unitOfWork.Repository<DeliveryNoteItem>().AddAsync(item);
                }

                await _unitOfWork.SaveChangesAsync();

                if (deliveryNote.QuotationId.HasValue)
                {
                    await UpdateQuotationDeliveryStatus(deliveryNote.QuotationId.Value);
                }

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
                var quotation = await _unitOfWork.Repository<Quotation>()
                    .Query()
                    .Include(q => q.Customer)
                    .Include(q => q.Items)
                    .FirstOrDefaultAsync(q => q.Id == quotationId && !q.IsDeleted);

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
                    foreach (var quoteItem in quotation.Items)
                    {
                        items.Add(new DeliveryNoteItem
                        {
                            ProductId = quoteItem.ProductId ?? 0,
                            ProductName = quoteItem.ProductName,
                            ProductSku = quoteItem.ProductSku,
                            QuantityDelivered = quoteItem.Quantity,
                            QuantityRemaining = 0,
                            QuotationItemId = quoteItem.Id,
                            Notes = quoteItem.Notes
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
            var existing = await _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Include(dn => dn.Items)
                .FirstOrDefaultAsync(dn => dn.Id == deliveryNote.Id && !dn.IsDeleted);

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

            _unitOfWork.Repository<DeliveryNote>().Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return existing;
        }

        public async Task<DeliveryNote> UpdateDeliveryNoteStatusAsync(int deliveryNoteId, DeliveryNoteStatus status, string? note = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var deliveryNote = await _unitOfWork.Repository<DeliveryNote>()
                    .Query()
                    .Include(dn => dn.Items)
                    .FirstOrDefaultAsync(dn => dn.Id == deliveryNoteId && !dn.IsDeleted);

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

                _unitOfWork.Repository<DeliveryNote>().Update(deliveryNote);
                await _unitOfWork.SaveChangesAsync();

                if (deliveryNote.QuotationId.HasValue)
                {
                    await UpdateQuotationDeliveryStatus(deliveryNote.QuotationId.Value);
                }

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
            var deliveryNote = await _unitOfWork.Repository<DeliveryNote>().GetByIdAsync(id);
            if (deliveryNote == null)
                return false;

            _unitOfWork.Repository<DeliveryNote>().Delete(deliveryNote);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteDeliveryNoteAsync(int id, string deletedBy)
        {
            var deliveryNote = await _unitOfWork.Repository<DeliveryNote>().GetByIdAsync(id);
            if (deliveryNote == null)
                return false;

            deliveryNote.IsDeleted = true;
            deliveryNote.DeletedAt = DateTime.UtcNow;
            deliveryNote.UpdatedBy = deletedBy;

            _unitOfWork.Repository<DeliveryNote>().Update(deliveryNote);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<IEnumerable<DeliveryNoteItem>> GetDeliveryNoteItemsAsync(int deliveryNoteId)
        {
            return await _unitOfWork.Repository<DeliveryNoteItem>()
                .Query()
                .Include(i => i.Product)
                .Where(i => i.DeliveryNoteId == deliveryNoteId)
                .OrderBy(i => i.Id)
                .ToListAsync();
        }

        public async Task<bool> CanBeReturnedAsync(int deliveryNoteId)
        {
            var deliveryNote = await GetDeliveryNoteByIdAsync(deliveryNoteId);
            if (deliveryNote == null)
                return false;

            return (deliveryNote.Status == DeliveryNoteStatus.Delivered ||
                    deliveryNote.Status == DeliveryNoteStatus.PartiallyDelivered) &&
                   deliveryNote.ReceivedAt.HasValue &&
                   (DateTime.UtcNow - deliveryNote.ReceivedAt.Value).TotalDays <= 14 &&
                   !deliveryNote.IsDeleted;
        }

        public async Task<Dictionary<int, int>> GetPendingDeliveryQuantitiesAsync(int quotationId)
        {
            var deliveredQuantities = new Dictionary<int, int>();

            var deliveryNotes = await _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Include(dn => dn.Items)
                .Where(dn => dn.QuotationId == quotationId && !dn.IsDeleted &&
                             dn.Status != DeliveryNoteStatus.Cancelled)
                .ToListAsync();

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
            var query = _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Where(dn => !dn.IsDeleted);

            if (fromDate.HasValue)
                query = query.Where(dn => dn.DeliveryDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(dn => dn.DeliveryDate.Date <= toDate.Value.Date);

            var deliveriesList = await query.ToListAsync();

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
                csv.AppendLine($"\"{dn.DeliveryNoteNumber}\",\"{dn.DeliveryDate:yyyy-MM-dd HH:mm}\",\"{dn.Customer?.FullName ?? "N/A"}\",\"{dn.Status}\",\"{dn.TrackingNumber ?? "N/A"}\",\"{dn.Carrier ?? "N/A"}\",\"{dn.ExpectedDeliveryDate:yyyy-MM-dd}\",\"{dn.ReceivedAt:yyyy-MM-dd HH:mm}\",\"{dn.ReceivedBy ?? "N/A"}\",\"{(dn.Notes ?? "").Replace("\"", "\"\"")}\"");
            }
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        private async Task UpdateQuotationDeliveryStatus(int quotationId)
        {
            var quotation = await _unitOfWork.Repository<Quotation>().GetByIdAsync(quotationId);
            if (quotation == null) return;

            // Check if all items from quotation have been delivered
            var totalDelivered = await _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Where(dn => dn.QuotationId == quotationId && !dn.IsDeleted && dn.Status == DeliveryNoteStatus.Delivered)
                .SelectMany(dn => dn.Items)
                .SumAsync(i => i.QuantityDelivered);

            var quotationTotal = await _unitOfWork.Repository<QuotationItem>()
                .Query()
                .Where(qi => qi.QuotationId == quotationId)
                .SumAsync(qi => qi.Quantity);

            // Could update a custom property on quotation if exists
            quotation.DeliveryStatus = totalDelivered >= quotationTotal ? "FullyDelivered" : "PartiallyDelivered";

            _unitOfWork.Repository<Quotation>().Update(quotation);
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task<string> GenerateDeliveryNoteNumberAsync()
        {
            var today = DateTime.Now.ToString("yyyyMMdd");
            var lastDelivery = await _unitOfWork.Repository<DeliveryNote>()
                .Query()
                .Where(dn => !dn.IsDeleted && dn.DeliveryNoteNumber.StartsWith($"DN-{today}"))
                .OrderByDescending(dn => dn.Id)
                .FirstOrDefaultAsync();

            if (lastDelivery == null)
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