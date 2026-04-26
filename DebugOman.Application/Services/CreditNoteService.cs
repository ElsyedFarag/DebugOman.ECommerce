using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class CreditNoteService : ICreditNoteService
    {
        private readonly IRepository<CreditNote> _creditNoteRepository;
        private readonly IRepository<CreditNoteItem> _creditNoteItemRepository;
        private readonly IRepository<DeliveryNote> _deliveryNoteRepository;
        private readonly IRepository<DeliveryNoteItem> _deliveryNoteItemRepository;
        private readonly IRepository<Quotation> _quotationRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;

        public CreditNoteService(
            IRepository<CreditNote> creditNoteRepository,
            IRepository<CreditNoteItem> creditNoteItemRepository,
            IRepository<DeliveryNote> deliveryNoteRepository,
            IRepository<DeliveryNoteItem> deliveryNoteItemRepository,
            IRepository<Quotation> quotationRepository,
            IRepository<Product> productRepository,
            IRepository<Customer> customerRepository,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService)
        {
            _creditNoteRepository = creditNoteRepository;
            _creditNoteItemRepository = creditNoteItemRepository;
            _deliveryNoteRepository = deliveryNoteRepository;
            _deliveryNoteItemRepository = deliveryNoteItemRepository;
            _quotationRepository = quotationRepository;
            _productRepository = productRepository;
            _customerRepository = customerRepository;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
        }

        public async Task<CreditNote?> GetCreditNoteByIdAsync(int id)
        {
            return await _creditNoteRepository.FirstOrDefaultAsync(
                predicate: cn => cn.Id == id && !cn.IsDeleted,
                include: cn => cn
                    .Include(x => x.Customer)
                    .Include(x => x.Quotation)
                    .Include(x => x.DeliveryNote)
                    .Include(x => x.Items)
                        .ThenInclude(i => i.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<CreditNote>> GetAllCreditNotesAsync(DateTime? fromDate = null, DateTime? toDate = null, CreditNoteStatus? status = null, CreditNoteType? type = null)
        {
            var query = await _creditNoteRepository.GetAllAsync(
                predicate: cn => !cn.IsDeleted,
                include: cn => cn
                    .Include(x => x.Customer),
                asNoTracking: true);

            var result = query.AsQueryable();

            if (fromDate.HasValue)
                result = result.Where(cn => cn.CreditNoteDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                result = result.Where(cn => cn.CreditNoteDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                result = result.Where(cn => cn.Status == status.Value);
            if (type.HasValue)
                result = result.Where(cn => cn.CreditNoteType == type.Value);

            return result.OrderByDescending(cn => cn.CreditNoteDate).ToList();
        }

        public async Task<CreditNote> CreateCreditNoteAsync(CreditNote creditNote, List<CreditNoteItem> items)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                creditNote.CreditNoteNumber = await GenerateCreditNoteNumberAsync();
                creditNote.CreatedAt = DateTime.UtcNow;
                creditNote.Status = CreditNoteStatus.Pending;

                var customer = await _customerRepository.GetByIdAsync(creditNote.CustomerId);
                if (customer == null)
                    throw new Exception("Customer not found");

                var processedItems = new List<CreditNoteItem>();

                foreach (var item in items)
                {
                    var newItem = new CreditNoteItem();

                    if (item.ProductId > 0)
                    {
                        var product = await _productRepository.GetByIdAsync(item.ProductId);
                        if (product != null)
                        {
                            newItem.ProductId = product.Id;
                            newItem.ProductName = product.Name;
                        }
                        else
                        {
                            newItem.ProductName = item.ProductName;
                        }
                    }
                    else
                    {
                        newItem.ProductName = item.ProductName;
                    }

                    newItem.Quantity = item.Quantity;
                    newItem.UnitPrice = item.UnitPrice;
                    newItem.ReturnReason = item.ReturnReason;
                    newItem.CreatedAt = DateTime.UtcNow;

                    processedItems.Add(newItem);
                }

                await _creditNoteRepository.AddAsync(creditNote);
                await _unitOfWork.SaveChangesAsync();

                foreach (var item in processedItems)
                {
                    item.CreditNoteId = creditNote.Id;
                    await _creditNoteItemRepository.AddAsync(item);
                }

                await _unitOfWork.SaveChangesAsync();

                creditNote.Items = processedItems;
                creditNote.CalculateTotals();
                _creditNoteRepository.Update(creditNote);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return creditNote;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception($"Failed to create credit note: {ex.Message}", ex);
            }
        }

        public async Task<CreditNote> CreateReturnFromDeliveryNoteAsync(int deliveryNoteId, string reason, List<CreditNoteItem> items, string createdBy)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var deliveryNote = await _deliveryNoteRepository.FirstOrDefaultAsync(
                    predicate: dn => dn.Id == deliveryNoteId && !dn.IsDeleted,
                    include: dn => dn
                        .Include(x => x.Customer)
                        .Include(x => x.Items),
                    asNoTracking: false);

                if (deliveryNote == null)
                    throw new Exception("Delivery note not found");

                if (!await CanBeReturnedAsync(deliveryNoteId))
                    throw new Exception("Delivery note cannot be returned");

                var creditNote = new CreditNote
                {
                    CreditNoteType = CreditNoteType.Return,
                    DeliveryNoteId = deliveryNoteId,
                    QuotationId = deliveryNote.QuotationId,
                    CustomerId = deliveryNote.CustomerId,
                    CreditNoteDate = DateTime.UtcNow,
                    Reason = reason,
                    Status = CreditNoteStatus.Pending,
                    CreatedBy = createdBy,
                    TaxRate = 15
                };

                var processedItems = new List<CreditNoteItem>();

                foreach (var item in items)
                {
                    var matchingItem = deliveryNote.Items.FirstOrDefault(di => di.ProductId == item.ProductId);

                    processedItems.Add(new CreditNoteItem
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName ?? (matchingItem?.ProductName ?? "Unknown"),
                        Quantity = item.Quantity,
                        UnitPrice = matchingItem?.Product != null ?
                            await GetProductPrice(matchingItem.ProductId) : item.UnitPrice,
                        ReturnReason = item.ReturnReason ?? reason,
                        DeliveryNoteItemId = matchingItem?.Id
                    });
                }

                var createdCreditNote = await CreateCreditNoteAsync(creditNote, processedItems);
                await UpdateDeliveryNoteReturnStatus(deliveryNoteId);

                await transaction.CommitAsync();
                return createdCreditNote;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<CreditNote> CreateDiscountCreditNoteAsync(int quotationId, decimal discountAmount, string reason, string createdBy)
        {
            var quotation = await _quotationRepository.GetByIdAsync(quotationId);
            if (quotation == null)
                throw new Exception("Quotation not found");

            var creditNote = new CreditNote
            {
                CreditNoteType = CreditNoteType.Discount,
                QuotationId = quotationId,
                CustomerId = quotation.CustomerId,
                CreditNoteDate = DateTime.UtcNow,
                Reason = reason,
                CreatedBy = createdBy,
                TaxRate = quotation.TaxRate
            };

            var items = new List<CreditNoteItem>
            {
                new CreditNoteItem
                {
                    ProductName = "Adjustment/Discount",
                    Quantity = 1,
                    UnitPrice = -discountAmount,
                    ReturnReason = reason
                }
            };

            var createdCreditNote = await CreateCreditNoteAsync(creditNote, items);
            return createdCreditNote;
        }

        public async Task<CreditNote> UpdateCreditNoteAsync(CreditNote creditNote)
        {
            var existing = await _creditNoteRepository.FirstOrDefaultAsync(
                predicate: cn => cn.Id == creditNote.Id && !cn.IsDeleted,
                include: cn => cn.Include(x => x.Items),
                asNoTracking: false);

            if (existing == null)
                throw new Exception("Credit note not found");

            if (existing.Status != CreditNoteStatus.Pending)
                throw new Exception($"Cannot modify credit note with status: {existing.Status}");

            existing.Reason = creditNote.Reason;
            existing.TaxRate = creditNote.TaxRate;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = creditNote.UpdatedBy;

            existing.CalculateTotals();

            _creditNoteRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return existing;
        }

        public async Task<CreditNote> ApproveCreditNoteAsync(int id, string approvedBy)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var creditNote = await _creditNoteRepository.FirstOrDefaultAsync(
                    predicate: cn => cn.Id == id && !cn.IsDeleted,
                    asNoTracking: false);

                if (creditNote == null)
                    throw new Exception("Credit note not found");

                if (creditNote.Status != CreditNoteStatus.Pending)
                    throw new Exception($"Cannot approve credit note with status: {creditNote.Status}");

                creditNote.Status = CreditNoteStatus.Approved;
                creditNote.ApprovedAt = DateTime.UtcNow;
                creditNote.ApprovedBy = approvedBy;
                creditNote.UpdatedAt = DateTime.UtcNow;

                _creditNoteRepository.Update(creditNote);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                return creditNote;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<CreditNote> ApplyCreditNoteAsync(int id)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var creditNote = await _creditNoteRepository.FirstOrDefaultAsync(
                    predicate: cn => cn.Id == id && !cn.IsDeleted,
                    asNoTracking: false);

                if (creditNote == null)
                    throw new Exception("Credit note not found");

                if (creditNote.Status != CreditNoteStatus.Approved)
                    throw new Exception($"Credit note must be approved before applying. Current status: {creditNote.Status}");

                creditNote.Status = CreditNoteStatus.Applied;
                creditNote.UpdatedAt = DateTime.UtcNow;

                _creditNoteRepository.Update(creditNote);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                return creditNote;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<CreditNote> RejectCreditNoteAsync(int id, string rejectionReason)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var creditNote = await _creditNoteRepository.FirstOrDefaultAsync(
                    predicate: cn => cn.Id == id && !cn.IsDeleted,
                    asNoTracking: false);

                if (creditNote == null)
                    throw new Exception("Credit note not found");

                if (creditNote.Status != CreditNoteStatus.Pending)
                    throw new Exception($"Cannot reject credit note with status: {creditNote.Status}");

                creditNote.Status = CreditNoteStatus.Rejected;
                creditNote.Reason = $"{creditNote.Reason}\nRejection reason: {rejectionReason}";
                creditNote.UpdatedAt = DateTime.UtcNow;

                _creditNoteRepository.Update(creditNote);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                return creditNote;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteCreditNoteAsync(int id)
        {
            var creditNote = await _creditNoteRepository.GetByIdAsync(id);
            if (creditNote == null)
                return false;

            _creditNoteRepository.Delete(creditNote);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteCreditNoteAsync(int id, string deletedBy)
        {
            var creditNote = await _creditNoteRepository.GetByIdAsync(id);
            if (creditNote == null)
                return false;

            creditNote.IsDeleted = true;
            creditNote.DeletedAt = DateTime.UtcNow;
            creditNote.UpdatedBy = deletedBy;

            _creditNoteRepository.Update(creditNote);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<decimal> GetCustomerTotalCreditNotesAsync(int customerId)
        {
            var creditNotes = await _creditNoteRepository.GetAllAsync(
                predicate: cn => cn.CustomerId == customerId &&
                                !cn.IsDeleted &&
                                cn.Status == CreditNoteStatus.Applied,
                asNoTracking: true);

            return creditNotes.Sum(cn => cn.TotalCreditAmount);
        }

        public async Task<bool> IsCreditNoteAppliedAsync(int id)
        {
            var creditNote = await _creditNoteRepository.GetByIdAsync(id);
            return creditNote?.Status == CreditNoteStatus.Applied;
        }

        public async Task<IEnumerable<CreditNoteItem>> GetCreditNoteItemsAsync(int creditNoteId)
        {
            return await _creditNoteItemRepository.GetAllAsync(
                predicate: i => i.CreditNoteId == creditNoteId,
                include: q => q.Include(i => i.Product),
                asNoTracking: true);
        }

        public async Task<bool> CanBeReturnedAsync(int deliveryNoteId)
        {
            var deliveryNote = await _deliveryNoteRepository.FirstOrDefaultAsync(
                predicate: dn => dn.Id == deliveryNoteId && !dn.IsDeleted,
                asNoTracking: true);

            if (deliveryNote == null)
                return false;

            var existingCreditNotes = await _creditNoteRepository.GetAllAsync(
                predicate: cn => cn.DeliveryNoteId == deliveryNoteId &&
                                !cn.IsDeleted &&
                                cn.Status != CreditNoteStatus.Rejected &&
                                cn.Status != CreditNoteStatus.Cancelled,
                asNoTracking: true);

            if (existingCreditNotes.Any())
                return false;

            return (deliveryNote.Status == DeliveryNoteStatus.Delivered ||
                    deliveryNote.Status == DeliveryNoteStatus.PartiallyDelivered) &&
                   deliveryNote.ReceivedAt.HasValue &&
                   (DateTime.UtcNow - deliveryNote.ReceivedAt.Value).TotalDays <= 14;
        }

        public async Task<CreditNoteStatistics> GetCreditNoteStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _creditNoteRepository.GetAllAsync(
                predicate: cn => !cn.IsDeleted,
                include: null,
                asNoTracking: true);

            var creditNotesQuery = query.AsQueryable();

            if (fromDate.HasValue)
                creditNotesQuery = creditNotesQuery.Where(cn => cn.CreditNoteDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                creditNotesQuery = creditNotesQuery.Where(cn => cn.CreditNoteDate.Date <= toDate.Value.Date);

            var creditNotesList = creditNotesQuery.ToList();

            var stats = new CreditNoteStatistics
            {
                TotalCreditNotes = creditNotesList.Count,
                TotalCreditAmount = creditNotesList.Sum(cn => cn.TotalCreditAmount),

                PendingCount = creditNotesList.Count(cn => cn.Status == CreditNoteStatus.Pending),
                ApprovedCount = creditNotesList.Count(cn => cn.Status == CreditNoteStatus.Approved),
                AppliedCount = creditNotesList.Count(cn => cn.Status == CreditNoteStatus.Applied),
                RejectedCount = creditNotesList.Count(cn => cn.Status == CreditNoteStatus.Rejected),
                CancelledCount = creditNotesList.Count(cn => cn.Status == CreditNoteStatus.Cancelled),

                ReturnCreditAmount = creditNotesList.Where(cn => cn.CreditNoteType == CreditNoteType.Return).Sum(cn => cn.TotalCreditAmount),
                DiscountCreditAmount = creditNotesList.Where(cn => cn.CreditNoteType == CreditNoteType.Discount).Sum(cn => cn.TotalCreditAmount),
                WriteOffCreditAmount = creditNotesList.Where(cn => cn.CreditNoteType == CreditNoteType.WriteOff).Sum(cn => cn.TotalCreditAmount),

                ReturnCount = creditNotesList.Count(cn => cn.CreditNoteType == CreditNoteType.Return),
                DiscountCount = creditNotesList.Count(cn => cn.CreditNoteType == CreditNoteType.Discount),
                WriteOffCount = creditNotesList.Count(cn => cn.CreditNoteType == CreditNoteType.WriteOff)
            };

            stats.ApprovalRate = stats.TotalCreditNotes > 0
                ? Math.Round((double)(stats.ApprovedCount + stats.AppliedCount) / stats.TotalCreditNotes * 100, 2)
                : 0;

            stats.ApplicationRate = stats.ApprovedCount > 0
                ? Math.Round((double)stats.AppliedCount / stats.ApprovedCount * 100, 2)
                : 0;

            return stats;
        }

        public async Task<byte[]> ExportCreditNotesToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var creditNotes = await GetAllCreditNotesAsync(fromDate, toDate);
            var csv = new StringBuilder();
            csv.AppendLine("Credit Note Number,Date,Customer,Type,Status,Total Amount,Tax Rate,Reason");

            foreach (var cn in creditNotes)
            {
                csv.AppendLine($"\"{cn.CreditNoteNumber}\",\"{cn.CreditNoteDate:yyyy-MM-dd HH:mm}\",\"{cn.Customer?.FullName ?? "N/A"}\",\"{cn.CreditNoteType}\",\"{cn.Status}\",{cn.TotalCreditAmount:F3},{cn.TaxRate}%,\"{cn.Reason ?? ""}\"");
            }
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        private async Task<string> GenerateCreditNoteNumberAsync()
        {
            var today = DateTime.Now.ToString("yyyyMMdd");
            var lastCreditNote = await _creditNoteRepository.FirstOrDefaultAsync(
                predicate: cn => !cn.IsDeleted && cn.CreditNoteNumber.StartsWith($"CN-{today}"),
                 q => q.OrderByDescending(o => o.Id),
                asNoTracking: true);

            if (lastCreditNote == null || string.IsNullOrEmpty(lastCreditNote.CreditNoteNumber))
                return $"CN-{today}-0001";

            var parts = lastCreditNote.CreditNoteNumber.Split('-');
            if (parts.Length == 3 && parts[1] == today && int.TryParse(parts[2], out int num))
                return $"CN-{today}-{(num + 1):D4}";

            return $"CN-{today}-0001";
        }

        private async Task<decimal> GetProductPrice(int productId)
        {
            var product = await _productRepository.GetByIdAsync(productId);
            return product?.Price ?? 0;
        }

        private async Task UpdateDeliveryNoteReturnStatus(int deliveryNoteId)
        {
            var deliveryNote = await _deliveryNoteRepository.FirstOrDefaultAsync(
                predicate: dn => dn.Id == deliveryNoteId && !dn.IsDeleted,
                include: dn => dn.Include(x => x.Items),
                asNoTracking: false);

            if (deliveryNote != null && deliveryNote.Status == DeliveryNoteStatus.Delivered)
            {
                deliveryNote.Status = DeliveryNoteStatus.Returned;
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }

}