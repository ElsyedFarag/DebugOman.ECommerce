using DebugOman.Application.DTOs;
using DebugOman.Application.Helpers.Builders;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class PurchaseReturnService : IPurchaseReturnService
    {
        private readonly IRepository<PurchaseReturn> _purchaseReturnRepository;
        private readonly IRepository<PurchaseReturnLine> _purchaseReturnLineRepository;
        private readonly IRepository<PurchaseOrder> _purchaseOrderRepository;
        private readonly IRepository<PurchaseOrderLine> _purchaseOrderLineRepository;
        private readonly IRepository<Inventory> _inventoryRepository;
        private readonly IRepository<GoodsReceiveLine> _goodsReceiveLineRepository;
        private readonly IUnitOfWork _unitOfWork;

        public PurchaseReturnService(
            IRepository<PurchaseReturn> purchaseReturnRepository,
            IRepository<PurchaseReturnLine> purchaseReturnLineRepository,
            IRepository<PurchaseOrder> purchaseOrderRepository,
            IRepository<PurchaseOrderLine> purchaseOrderLineRepository,
            IRepository<Inventory> inventoryRepository,
            IRepository<GoodsReceiveLine> goodsReceiveLineRepository,
            IUnitOfWork unitOfWork)
        {
            _purchaseReturnRepository = purchaseReturnRepository;
            _purchaseReturnLineRepository = purchaseReturnLineRepository;
            _purchaseOrderRepository = purchaseOrderRepository;
            _purchaseOrderLineRepository = purchaseOrderLineRepository;
            _inventoryRepository = inventoryRepository;
            _goodsReceiveLineRepository = goodsReceiveLineRepository;
            _unitOfWork = unitOfWork;
        }

        // ========================
        // Basic CRUD Operations
        // ========================

        public async Task<PurchaseReturn> GetByIdAsync(int id)
        {
            return await _purchaseReturnRepository.FirstOrDefaultAsync(
                predicate: pr => pr.Id == id,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                        .ThenInclude(po => po.Supplier)
                    .Include(pr => pr.PurchaseReturnLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseReturn>> GetAllAsync()
        {
            return await _purchaseReturnRepository.GetAllAsync(
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                        .ThenInclude(po => po.Supplier)
                    .Include(pr => pr.PurchaseReturnLines),
                orderBy: q => q.OrderByDescending(pr => pr.ReturnDate),
                asNoTracking: true);
        }

        public async Task<PurchaseReturn> CreateReturnAsync(int purchaseOrderId, List<ReturnItemDto> items, string reason)
        {
            var purchaseOrder = await _purchaseOrderRepository.FirstOrDefaultAsync(
                predicate: po => po.Id == purchaseOrderId,
                include: q => q.Include(po => po.PurchaseOrderLines),
                asNoTracking: true);

            if (purchaseOrder == null)
                throw new Exception("Purchase Order not found");

            if (purchaseOrder.Status == PurchaseOrderStatus.Cancelled)
                throw new Exception("Cannot return goods for cancelled purchase order");

            // Validate items
            foreach (var item in items)
            {
                if (!await CanReturnGoodsAsync(purchaseOrderId, item.ProductId, item.Quantity))
                    throw new Exception($"Cannot return {item.Quantity} units of product ID {item.ProductId}");
            }

            // Create purchase return
            var purchaseReturn = new PurchaseReturn
            {
                PurchaseOrderId = purchaseOrderId,
                ReturnDate = DateTime.UtcNow,
                Reason = reason,
                TotalAmount = 0,
                PurchaseReturnLines = new List<PurchaseReturnLine>()
            };

            await _purchaseReturnRepository.AddAsync(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            decimal totalAmount = 0;

            foreach (var item in items)
            {
                var orderLine = purchaseOrder.PurchaseOrderLines.FirstOrDefault(l => l.ProductId == item.ProductId);

                var returnLine = new PurchaseReturnLine
                {
                    PurchaseReturnId = purchaseReturn.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    TotalCost = item.Quantity * item.UnitCost
                };

                await _purchaseReturnLineRepository.AddAsync(returnLine);
                totalAmount += returnLine.TotalCost;

                // Update inventory (decrease stock)
                await UpdateInventoryAsync(item.ProductId, -item.Quantity);
            }

            purchaseReturn.TotalAmount = totalAmount;
            _purchaseReturnRepository.Update(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            return purchaseReturn;
        }

        public async Task UpdateReturnAsync(PurchaseReturn purchaseReturn)
        {
            var existing = await _purchaseReturnRepository.GetByIdAsync(purchaseReturn.Id);
            if (existing == null)
                throw new Exception("Purchase Return not found");

            existing.Reason = purchaseReturn.Reason;
            _purchaseReturnRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteReturnAsync(int id)
        {
            var purchaseReturn = await GetReturnWithDetailsAsync(id);
            if (purchaseReturn == null)
                throw new Exception("Purchase Return not found");

            // Restore inventory for each returned item
            foreach (var line in purchaseReturn.PurchaseReturnLines)
            {
                await UpdateInventoryAsync(line.ProductId, line.Quantity);
            }

            _purchaseReturnRepository.Delete(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Query Operations
        // ========================

        public async Task<IEnumerable<PurchaseReturn>> GetReturnsByOrderAsync(int purchaseOrderId)
        {
            return await _purchaseReturnRepository.GetAllAsync(
                predicate: pr => pr.PurchaseOrderId == purchaseOrderId,
                include: q => q
                    .Include(pr => pr.PurchaseReturnLines)
                        .ThenInclude(line => line.Product),
                orderBy: q => q.OrderByDescending(pr => pr.ReturnDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseReturn>> GetReturnsByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            return await _purchaseReturnRepository.GetAllAsync(
                predicate: pr => pr.ReturnDate >= fromDate && pr.ReturnDate <= toDate,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                        .ThenInclude(po => po.Supplier)
                    .Include(pr => pr.PurchaseReturnLines),
                orderBy: q => q.OrderByDescending(pr => pr.ReturnDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseReturn>> GetReturnsBySupplierAsync(int supplierId)
        {
            return await _purchaseReturnRepository.GetAllAsync(
                predicate: pr => pr.PurchaseOrder.SupplierId == supplierId,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                    .Include(pr => pr.PurchaseReturnLines),
                orderBy: q => q.OrderByDescending(pr => pr.ReturnDate),
                asNoTracking: true);
        }

        public async Task<PurchaseReturn?> GetReturnWithDetailsAsync(int id)
        {
            return await _purchaseReturnRepository.FirstOrDefaultAsync(
                predicate: pr => pr.Id == id,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                        .ThenInclude(po => po.Supplier)
                    .Include(pr => pr.PurchaseReturnLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true);
        }

        // ========================
        // Validation
        // ========================

        public async Task<bool> CanReturnGoodsAsync(int purchaseOrderId, int productId, int quantity)
        {
            var availableQuantity = await GetAvailableReturnQuantityAsync(purchaseOrderId, productId);
            return quantity <= availableQuantity && quantity > 0;
        }

        public async Task<decimal> GetAvailableReturnQuantityAsync(int purchaseOrderId, int productId)
        {
            // Get total received quantity
            var receivedLines = await _goodsReceiveLineRepository.GetAllAsync(
                predicate: grl => grl.GoodsReceiveNote.PurchaseOrderId == purchaseOrderId &&
                                  grl.ProductId == productId,
                asNoTracking: true);

            var totalReceived = receivedLines.Sum(rl => rl.Quantity);

            // Get already returned quantity
            var returns = await GetReturnsByOrderAsync(purchaseOrderId);
            var returnedQuantity = returns
                .SelectMany(r => r.PurchaseReturnLines)
                .Where(rl => rl.ProductId == productId)
                .Sum(rl => rl.Quantity);

            return totalReceived - returnedQuantity;
        }

        public async Task<bool> IsReturnWithinLimitAsync(int purchaseOrderId, DateTime returnDate)
        {
            var purchaseOrder = await _purchaseOrderRepository.GetByIdAsync(purchaseOrderId);
            if (purchaseOrder == null) return false;

            // Allow returns within 30 days of order completion
            var daysLimit = 30;
            return (returnDate - purchaseOrder.OrderDate).Days <= daysLimit;
        }

        // ========================
        // Reports & Statistics
        // ========================

        public async Task<decimal> GetTotalReturnValueAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var predicate = PredicateBuilder.True<PurchaseReturn>();

            if (fromDate.HasValue)
                predicate = predicate.And(pr => pr.ReturnDate >= fromDate.Value);

            if (toDate.HasValue)
                predicate = predicate.And(pr => pr.ReturnDate <= toDate.Value);

            var returns = await _purchaseReturnRepository.GetAllAsync(predicate: predicate, asNoTracking: true);
            return returns.Sum(pr => pr.TotalAmount);
        }

        public async Task<Dictionary<string, decimal>> GetReturnValueBySupplierAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var predicate = PredicateBuilder.True<PurchaseReturn>();

            if (fromDate.HasValue)
                predicate = predicate.And(pr => pr.ReturnDate >= fromDate.Value);

            if (toDate.HasValue)
                predicate = predicate.And(pr => pr.ReturnDate <= toDate.Value);

            var returns = await _purchaseReturnRepository.GetAllAsync(
                predicate: predicate,
                include: q => q.Include(pr => pr.PurchaseOrder),
                asNoTracking: true);

            return returns
                .GroupBy(pr => pr.PurchaseOrder?.Supplier?.Name ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Sum(pr => pr.TotalAmount));
        }

        public async Task<Dictionary<string, int>> GetReturnReasonsStatisticsAsync()
        {
            var returns = await _purchaseReturnRepository.GetAllAsync(asNoTracking: true);

            return returns
                .Where(r => !string.IsNullOrEmpty(r.Reason))
                .GroupBy(r => r.Reason.Length > 30 ? r.Reason.Substring(0, 30) + "..." : r.Reason)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<int, int>> GetMonthlyReturnsCountAsync(int year)
        {
            var returns = await _purchaseReturnRepository.GetAllAsync(
                predicate: pr => pr.ReturnDate.Year == year,
                asNoTracking: true);

            var monthlyCount = new Dictionary<int, int>();

            for (int month = 1; month <= 12; month++)
            {
                monthlyCount[month] = returns.Count(pr => pr.ReturnDate.Month == month);
            }

            return monthlyCount;
        }

        // ========================
        // Approval Workflow
        // ========================

        public async Task<PurchaseReturn> ApproveReturnAsync(int returnId, string approvedBy)
        {
            var purchaseReturn = await GetReturnWithDetailsAsync(returnId);
            if (purchaseReturn == null)
                throw new Exception("Purchase Return not found");

            // Process the return - this is where you would update accounting, etc.
            purchaseReturn.Reason = $"[APPROVED by {approvedBy}] {purchaseReturn.Reason}";

            _purchaseReturnRepository.Update(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            return purchaseReturn;
        }

        public async Task<PurchaseReturn> RejectReturnAsync(int returnId, string rejectionReason)
        {
            var purchaseReturn = await GetReturnWithDetailsAsync(returnId);
            if (purchaseReturn == null)
                throw new Exception("Purchase Return not found");

            // Restore inventory
            foreach (var line in purchaseReturn.PurchaseReturnLines)
            {
                await UpdateInventoryAsync(line.ProductId, line.Quantity);
            }

            purchaseReturn.Reason = $"[REJECTED: {rejectionReason}] {purchaseReturn.Reason}";
            _purchaseReturnRepository.Update(purchaseReturn);

            // Delete the return lines
            foreach (var line in purchaseReturn.PurchaseReturnLines)
            {
                _purchaseReturnLineRepository.Delete(line);
            }

            await _unitOfWork.SaveChangesAsync();

            return purchaseReturn;
        }

        public async Task<PurchaseReturn> ProcessReturnAsync(int returnId, string processedBy)
        {
            var purchaseReturn = await GetReturnWithDetailsAsync(returnId);
            if (purchaseReturn == null)
                throw new Exception("Purchase Return not found");

            purchaseReturn.Reason = $"[PROCESSED by {processedBy} on {DateTime.UtcNow:yyyy-MM-dd}] {purchaseReturn.Reason}";

            _purchaseReturnRepository.Update(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            return purchaseReturn;
        }

        // ========================
        // Export
        // ========================

        public async Task<byte[]> ExportReturnsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var returns = await GetReturnsByDateRangeAsync(fromDate ?? DateTime.Now.AddMonths(-1), toDate ?? DateTime.Now);

            var csv = new StringBuilder();
            csv.AppendLine("Return ID,PO Number,Supplier,Return Date,Reason,Total Amount,Items");

            foreach (var ret in returns)
            {
                var items = string.Join("; ", ret.PurchaseReturnLines.Select(l => $"{l.Product?.Name} x{l.Quantity}"));
                csv.AppendLine($"\"{ret.Id}\",\"{ret.PurchaseOrder?.PONumber}\",\"{ret.PurchaseOrder?.Supplier?.Name}\",\"{ret.ReturnDate:yyyy-MM-dd}\",\"{ret.Reason}\",{ret.TotalAmount},\"{items}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        // ========================
        // Private Helper Methods
        // ========================

        private async Task UpdateInventoryAsync(int productId, int quantityChange)
        {
            var inventory = await _inventoryRepository.FirstOrDefaultAsync(i => i.ProductId == productId);

            if (inventory == null)
            {
                inventory = new Inventory
                {
                    ProductId = productId,
                    Quantity = quantityChange > 0 ? quantityChange : 0,
                    ReservedQuantity = 0,
                    SoldQuantity = 0,
                    MinimumStockThreshold = 0,
                    StockStatus = quantityChange > 0 ? StockStatus.InStock : StockStatus.OutOfStock,
                    UpdatedAt = DateTime.UtcNow
                };
                await _inventoryRepository.AddAsync(inventory);
            }
            else
            {
                inventory.Quantity += quantityChange;
                if (inventory.Quantity < 0) inventory.Quantity = 0;

                inventory.StockStatus = inventory.Quantity <= 0 ? StockStatus.OutOfStock :
                                       inventory.IsLowStock ? StockStatus.LowStock : StockStatus.InStock;
                inventory.UpdatedAt = DateTime.UtcNow;

                _inventoryRepository.Update(inventory);
            }

            await _unitOfWork.SaveChangesAsync();
        }
    }

}