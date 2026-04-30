using DebugOman.Application.DTOs;
using DebugOman.Application.Helpers.Builders;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class PurchaseOrderService : IPurchaseOrderService
    {
        private readonly IProductSupplierService _productSupplierService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IInventoryService _inventoryService;
        private readonly ILogger<PurchaseOrderService> _logger;

        public PurchaseOrderService(
            IProductSupplierService productSupplierService,
            IUnitOfWork unitOfWork,
            IInventoryService inventoryService,
            ILogger<PurchaseOrderService> logger)
        {
            _productSupplierService = productSupplierService;
            _unitOfWork = unitOfWork;
            _inventoryService = inventoryService;
            _logger = logger;
        }

        // ========================
        // Basic CRUD Operations
        // ========================

        public async Task<PurchaseOrder> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<PurchaseOrder>().FirstOrDefaultAsync(
                predicate: po => po.Id == id,
                include: q => q
                    .Include(po => po.Supplier)
                    .Include(po => po.PurchaseOrderLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true) ?? new PurchaseOrder();
        }

        public async Task<IEnumerable<PurchaseOrder>> GetAllAsync()
        {
            return await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                include: q => q
                    .Include(po => po.Supplier)
                    .Include(po => po.PurchaseOrderLines),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        public async Task<PurchaseOrder> CreateAsync(PurchaseOrder order)
        {
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(order.SupplierId);
            if (supplier == null)
                throw new Exception("Supplier not found");

            if (string.IsNullOrEmpty(order.PONumber))
            {
                order.PONumber = await GeneratePONumberAsync();
            }

            if (!await IsPONumberUniqueAsync(order.PONumber))
                throw new Exception($"PO Number '{order.PONumber}' already exists");

            order.SubTotal = order.PurchaseOrderLines.Sum(l => l.TotalCost);
            order.Tax = order.SubTotal * 0.05m;
            order.TotalAmount = order.SubTotal + order.Tax;
            order.OrderDate = DateTime.UtcNow;
            order.CreatedAt = DateTime.UtcNow;
            order.Status = PurchaseOrderStatus.Draft;

            await _unitOfWork.Repository<PurchaseOrder>().AddAsync(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task UpdateAsync(PurchaseOrder order)
        {
            var existing = await _unitOfWork.Repository<PurchaseOrder>().GetByIdAsync(order.Id);
            if (existing == null)
                throw new Exception("Purchase Order not found");

            if (existing.Status != PurchaseOrderStatus.Draft)
                throw new Exception("Only draft orders can be edited");

            existing.ExpectedDeliveryDate = order.ExpectedDeliveryDate;
            existing.Notes = order.Notes;

            _unitOfWork.Repository<PurchaseOrder>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var order = await _unitOfWork.Repository<PurchaseOrder>().GetByIdAsync(id);
            if (order == null)
                throw new Exception("Purchase Order not found");

            if (order.Status != PurchaseOrderStatus.Draft)
                throw new Exception("Only draft orders can be deleted");

            _unitOfWork.Repository<PurchaseOrder>().Delete(order);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Query Operations
        // ========================

        public async Task<IEnumerable<PurchaseOrder>> GetOrdersBySupplierAsync(int supplierId)
        {
            return await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                predicate: po => po.SupplierId == supplierId,
                include: q => q.Include(po => po.PurchaseOrderLines),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseOrder>> GetOrdersByStatusAsync(PurchaseOrderStatus status)
        {
            return await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                predicate: po => po.Status == status,
                include: q => q.Include(po => po.Supplier),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseOrder>> GetPendingOrdersAsync()
        {
            return await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                predicate: po => po.Status == PurchaseOrderStatus.Ordered ||
                                po.Status == PurchaseOrderStatus.PartiallyReceived,
                include: q => q
                    .Include(po => po.Supplier)
                    .Include(po => po.PurchaseOrderLines),
                orderBy: q => q.OrderBy(po => po.ExpectedDeliveryDate),
                asNoTracking: true);
        }

        public async Task<PurchaseOrder?> GetOrderWithDetailsAsync(int id)
        {
            return await _unitOfWork.Repository<PurchaseOrder>().FirstOrDefaultAsync(
                predicate: po => po.Id == id,
                include: q => q
                    .Include(po => po.Supplier)
                    .Include(po => po.PurchaseOrderLines)
                        .ThenInclude(line => line.Product)
                    .Include(po => po.PurchaseOrderLines)
                        .ThenInclude(line => line.Product.Images),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseOrder>> SearchOrdersAsync(string searchTerm, DateTime? fromDate, DateTime? toDate)
        {
            var predicate = PredicateBuilder.True<PurchaseOrder>();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                predicate = predicate.And(po => po.PONumber.Contains(searchTerm) ||
                                                po.Supplier.Name.Contains(searchTerm));
            }

            if (fromDate.HasValue)
            {
                predicate = predicate.And(po => po.OrderDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                predicate = predicate.And(po => po.OrderDate <= toDate.Value);
            }

            return await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                predicate: predicate,
                include: q => q.Include(po => po.Supplier),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        // ========================
        // Order Management
        // ========================

        public async Task<PurchaseOrder> SubmitOrderAsync(int orderId)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
            if (order == null)
                throw new Exception("Purchase Order not found");

            if (order.Status != PurchaseOrderStatus.Draft)
                throw new Exception("Only draft orders can be submitted");

            if (!order.PurchaseOrderLines.Any())
                throw new Exception("Cannot submit order with no items");

            order.Status = PurchaseOrderStatus.Ordered;
            _unitOfWork.Repository<PurchaseOrder>().Update(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task<PurchaseOrder> CancelOrderAsync(int orderId, string reason)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
            if (order == null)
                throw new Exception("Purchase Order not found");

            if (order.Status == PurchaseOrderStatus.Completed)
                throw new Exception("Completed orders cannot be cancelled");

            order.Status = PurchaseOrderStatus.Cancelled;
            order.Notes = $"{order.Notes}\nCancelled: {reason}";

            _unitOfWork.Repository<PurchaseOrder>().Update(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task<PurchaseOrder> UpdateOrderStatusAsync(int orderId, PurchaseOrderStatus status)
        {
            var order = await _unitOfWork.Repository<PurchaseOrder>().GetByIdAsync(orderId);
            if (order == null)
                throw new Exception("Purchase Order not found");

            order.Status = status;
            _unitOfWork.Repository<PurchaseOrder>().Update(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        // ========================
        // Receiving Goods (Using InventoryService)
        // ========================

        public async Task<GoodsReceiveNote> ReceiveGoodsAsync(int orderId, List<ReceiveItemDto> items, string receivedBy)
        {
            // بدء ترانزكشن
            await using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                // جلب الـ order مع التتبع ولكن بدون تضمين Product
                var order = await _unitOfWork.Repository<PurchaseOrder>().FirstOrDefaultAsync(
                    predicate: po => po.Id == orderId,
                    include: q => q
                        .Include(po => po.Supplier)
                        .Include(po => po.PurchaseOrderLines)); // بدون ThenInclude Product

                if (order == null)
                    throw new Exception("Purchase Order not found");

                if (order.Status != PurchaseOrderStatus.Ordered && order.Status != PurchaseOrderStatus.PartiallyReceived)
                    throw new Exception("Only ordered or partially received orders can receive goods");

                // Create Goods Receive Note
                var receiveNote = new GoodsReceiveNote
                {
                    PurchaseOrderId = orderId,
                    ReceiveDate = DateTime.UtcNow,
                    ReceivedBy = receivedBy,
                    Status = GoodsReceiveStatus.Completed
                };

                await _unitOfWork.Repository<GoodsReceiveNote>().AddAsync(receiveNote);
                await _unitOfWork.SaveChangesAsync();

                foreach (var item in items)
                {
                    var orderLine = order.PurchaseOrderLines.FirstOrDefault(l => l.ProductId == item.ProductId);
                    if (orderLine == null)
                        throw new Exception($"Product ID {item.ProductId} not found in order");

                    var newReceived = orderLine.ReceivedQuantity + item.Quantity;
                    if (newReceived > orderLine.Quantity)
                        throw new Exception($"Cannot receive more than ordered quantity for product");

                    orderLine.ReceivedQuantity = newReceived;
                    _unitOfWork.Repository<PurchaseOrderLine>().Update(orderLine);

                    var receiveLine = new GoodsReceiveLine
                    {
                        GoodsReceiveNoteId = receiveNote.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitCost = item.UnitCost,
                        TotalCost = item.Quantity * item.UnitCost
                    };
                    await _unitOfWork.Repository<GoodsReceiveLine>().AddAsync(receiveLine);

                    // تحديث المخزون باستخدام InventoryService
                    await UpdateInventoryFromPurchaseAsync(item.ProductId, item.Quantity, item.UnitCost, order.PONumber);
                }

                var allLinesReceived = order.PurchaseOrderLines.All(l => l.ReceivedQuantity >= l.Quantity);
                if (allLinesReceived)
                {
                    order.Status = PurchaseOrderStatus.Completed;
                }
                else if (order.PurchaseOrderLines.Any(l => l.ReceivedQuantity > 0))
                {
                    order.Status = PurchaseOrderStatus.PartiallyReceived;
                }

                _unitOfWork.Repository<PurchaseOrder>().Update(order);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return receiveNote;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error receiving goods for order {OrderId}", orderId);
                throw;
            }
        }

        public async Task<GoodsReceiveNote> GetReceiveNoteByIdAsync(int receiveNoteId)
        {
            return await _unitOfWork.Repository<GoodsReceiveNote>().FirstOrDefaultAsync(
                predicate: grn => grn.Id == receiveNoteId,
                include: q => q
                    .Include(grn => grn.PurchaseOrder)
                    .Include(grn => grn.GoodsReceiveLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true) ?? new GoodsReceiveNote();
        }

        public async Task<IEnumerable<GoodsReceiveNote>> GetReceiveNotesByOrderAsync(int orderId)
        {
            return await _unitOfWork.Repository<GoodsReceiveNote>().GetAllAsync(
                predicate: grn => grn.PurchaseOrderId == orderId,
                include: q => q.Include(grn => grn.GoodsReceiveLines),
                orderBy: q => q.OrderByDescending(grn => grn.ReceiveDate),
                asNoTracking: true);
        }

        // ========================
        // Returns (Using InventoryService)
        // ========================

        public async Task<PurchaseReturn> ReturnGoodsAsync(int orderId, List<ReturnItemDto> items, string reason)
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await GetOrderWithDetailsAsync(orderId);
                if (order == null)
                    throw new Exception("Purchase Order not found");

                var purchaseReturn = new PurchaseReturn
                {
                    PurchaseOrderId = orderId,
                    ReturnDate = DateTime.UtcNow,
                    Reason = reason,
                    TotalAmount = 0
                };

                await _unitOfWork.Repository<PurchaseReturn>().AddAsync(purchaseReturn);
                await _unitOfWork.SaveChangesAsync();

                decimal totalAmount = 0;

                foreach (var item in items)
                {
                    if (!await CanReturnGoodsAsync(orderId, item.ProductId, item.Quantity))
                        throw new Exception($"Cannot return {item.Quantity} units of product ID {item.ProductId}");

                    var returnLine = new PurchaseReturnLine
                    {
                        PurchaseReturnId = purchaseReturn.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitCost = item.UnitCost,
                        TotalCost = item.Quantity * item.UnitCost
                    };
                    await _unitOfWork.Repository<PurchaseReturnLine>().AddAsync(returnLine);
                    totalAmount += returnLine.TotalCost;

                    // Update Inventory using InventoryService (decrease stock)
                    await UpdateInventoryFromReturnAsync(item.ProductId, item.Quantity, order.PONumber);
                }

                purchaseReturn.TotalAmount = totalAmount;
                _unitOfWork.Repository<PurchaseReturn>().Update(purchaseReturn);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return purchaseReturn;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error returning goods for order {OrderId}", orderId);
                throw;
            }
        }

        public async Task<PurchaseReturn> GetReturnByIdAsync(int returnId)
        {
            return await _unitOfWork.Repository<PurchaseReturn>().FirstOrDefaultAsync(
                predicate: pr => pr.Id == returnId,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                    .Include(pr => pr.PurchaseReturnLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true) ?? new PurchaseReturn();
        }

        public async Task<IEnumerable<PurchaseReturn>> GetReturnsByOrderAsync(int orderId)
        {
            return await _unitOfWork.Repository<PurchaseReturn>().GetAllAsync(
                predicate: pr => pr.PurchaseOrderId == orderId,
                include: q => q.Include(pr => pr.PurchaseReturnLines),
                orderBy: q => q.OrderByDescending(pr => pr.ReturnDate),
                asNoTracking: true);
        }

        // ========================
        // Validation
        // ========================

        public async Task<bool> IsPONumberUniqueAsync(string poNumber, int? excludeId = null)
        {
            if (excludeId.HasValue)
            {
                return !await _unitOfWork.Repository<PurchaseOrder>().ExistsAsync(po => po.PONumber == poNumber && po.Id != excludeId.Value);
            }
            return !await _unitOfWork.Repository<PurchaseOrder>().ExistsAsync(po => po.PONumber == poNumber);
        }

        public async Task<bool> CanReceiveGoodsAsync(int orderId)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
            if (order == null) return false;

            return order.Status == PurchaseOrderStatus.Ordered ||
                   order.Status == PurchaseOrderStatus.PartiallyReceived;
        }

        public async Task<bool> CanReturnGoodsAsync(int orderId, int productId, int quantity)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
            if (order == null) return false;

            var orderLine = order.PurchaseOrderLines.FirstOrDefault(l => l.ProductId == productId);
            if (orderLine == null) return false;

            var receivedQuantity = orderLine.ReceivedQuantity;

            var returns = await GetReturnsByOrderAsync(orderId);
            var returnedQuantity = returns
                .SelectMany(r => r.PurchaseReturnLines)
                .Where(rl => rl.ProductId == productId)
                .Sum(rl => rl.Quantity);

            var availableToReturn = receivedQuantity - returnedQuantity;
            return quantity <= availableToReturn && quantity > 0;
        }

        // ========================
        // Reports & Statistics
        // ========================

        public async Task<decimal> GetTotalPurchaseValueAsync(DateTime? fromDate, DateTime? toDate)
        {
            var predicate = PredicateBuilder.True<PurchaseOrder>();

            if (fromDate.HasValue)
                predicate = predicate.And(po => po.OrderDate >= fromDate.Value);

            if (toDate.HasValue)
                predicate = predicate.And(po => po.OrderDate <= toDate.Value);

            predicate = predicate.And(po => po.Status == PurchaseOrderStatus.Completed);

            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                predicate: predicate,
                asNoTracking: true);

            return orders.Sum(po => po.TotalAmount);
        }

        public async Task<Dictionary<string, int>> GetOrderStatusStatisticsAsync()
        {
            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(asNoTracking: true);

            return orders
                .GroupBy(po => po.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<int, int>> GetMonthlyOrderCountAsync(int year)
        {
            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                predicate: po => po.OrderDate.Year == year,
                asNoTracking: true);

            var monthlyCount = new Dictionary<int, int>();

            for (int month = 1; month <= 12; month++)
            {
                monthlyCount[month] = orders.Count(po => po.OrderDate.Month == month);
            }

            return monthlyCount;
        }

        // ========================
        // Private Helper Methods
        // ========================

        private async Task<string> GeneratePONumberAsync()
        {
            var today = DateTime.UtcNow.Date;
            var datePart = today.ToString("yyyyMMdd");

            var todayOrders = await _unitOfWork.Repository<PurchaseOrder>().GetAllAsync(
                x => x.PONumber.StartsWith($"PO-{datePart}"),
                q => q.OrderByDescending(po => po.Id),
                asNoTracking: true);

            int lastNumber = 0;

            if (todayOrders.Any())
            {
                var lastPONumber = todayOrders.First().PONumber;
                var numberPart = lastPONumber.Split('-').Last();
                int.TryParse(numberPart, out lastNumber);
            }

            int newNumber = lastNumber + 1;

            string newPONumber;

            do
            {
                newPONumber = $"PO-{datePart}-{newNumber:D4}";
                newNumber++;
            }
            while (await _unitOfWork.Repository<PurchaseOrder>().ExistsAsync(x => x.PONumber == newPONumber));

            return newPONumber;
        }

        // Update Inventory using InventoryService when receiving goods
        private async Task UpdateInventoryFromPurchaseAsync(int productId, int quantity, decimal unitCost, string poNumber)
        {
            try
            {
                // استخدام InventoryService الذي يدير التتبع بنفسه
                await _inventoryService.AdjustStockAsync(productId, quantity, $"Purchase Order {poNumber} - Received {quantity} units at {unitCost:C}");

                _logger.LogInformation($"Inventory updated for product {productId}: +{quantity} units from PO {poNumber}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating inventory for product {productId} from PO {poNumber}");
                throw;
            }
        }

        // Update Inventory using InventoryService when returning goods
        private async Task UpdateInventoryFromReturnAsync(int productId, int quantity, string poNumber)
        {
            try
            {
                // Decrease inventory by the returned quantity
                await _inventoryService.AdjustStockAsync(productId, -quantity, $"Return from Purchase Order {poNumber}");

                _logger.LogInformation($"Inventory updated for product {productId}: -{quantity} units returned from PO {poNumber}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating inventory for product {productId} return from PO {poNumber}");
                throw;
            }
        }
    }
}