using DebugOman.Application.Helpers.Builders;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace DebugOman.Application.Services
{
    public class PurchaseOrderService : IPurchaseOrderService
    {
        private readonly IRepository<PurchaseOrder> _purchaseOrderRepository;
        private readonly IRepository<PurchaseOrderLine> _purchaseOrderLineRepository;
        private readonly IRepository<GoodsReceiveNote> _goodsReceiveNoteRepository;
        private readonly IRepository<GoodsReceiveLine> _goodsReceiveLineRepository;
        private readonly IRepository<PurchaseReturn> _purchaseReturnRepository;
        private readonly IRepository<PurchaseReturnLine> _purchaseReturnLineRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Inventory> _inventoryRepository;
        private readonly IRepository<Supplier> _supplierRepository;
        private readonly IUnitOfWork _unitOfWork;

        public PurchaseOrderService(
            IRepository<PurchaseOrder> purchaseOrderRepository,
            IRepository<PurchaseOrderLine> purchaseOrderLineRepository,
            IRepository<GoodsReceiveNote> goodsReceiveNoteRepository,
            IRepository<GoodsReceiveLine> goodsReceiveLineRepository,
            IRepository<PurchaseReturn> purchaseReturnRepository,
            IRepository<PurchaseReturnLine> purchaseReturnLineRepository,
            IRepository<Product> productRepository,
            IRepository<Inventory> inventoryRepository,
            IRepository<Supplier> supplierRepository,
            IUnitOfWork unitOfWork)
        {
            _purchaseOrderRepository = purchaseOrderRepository;
            _purchaseOrderLineRepository = purchaseOrderLineRepository;
            _goodsReceiveNoteRepository = goodsReceiveNoteRepository;
            _goodsReceiveLineRepository = goodsReceiveLineRepository;
            _purchaseReturnRepository = purchaseReturnRepository;
            _purchaseReturnLineRepository = purchaseReturnLineRepository;
            _productRepository = productRepository;
            _inventoryRepository = inventoryRepository;
            _supplierRepository = supplierRepository;
            _unitOfWork = unitOfWork;
        }

        // ========================
        // Basic CRUD Operations
        // ========================

        public async Task<PurchaseOrder> GetByIdAsync(int id)
        {
            return await _purchaseOrderRepository.FirstOrDefaultAsync(
                predicate: po => po.Id == id,
                include: q => q
                    .Include(po => po.Supplier)
                    .Include(po => po.PurchaseOrderLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseOrder>> GetAllAsync()
        {
            return await _purchaseOrderRepository.GetAllAsync(
                include: q => q
                    .Include(po => po.Supplier)
                    .Include(po => po.PurchaseOrderLines),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        public async Task<PurchaseOrder> CreateAsync(PurchaseOrder order)
        {
            // Validate supplier exists
            var supplier = await _supplierRepository.GetByIdAsync(order.SupplierId);
            if (supplier == null)
                throw new Exception("Supplier not found");

            // Generate PO Number if not provided
            if (string.IsNullOrEmpty(order.PONumber))
            {
                order.PONumber = await GeneratePONumberAsync();
            }

            // Validate PO Number uniqueness
            if (!await IsPONumberUniqueAsync(order.PONumber))
                throw new Exception($"PO Number '{order.PONumber}' already exists");

            // Calculate totals
            order.SubTotal = order.PurchaseOrderLines.Sum(l => l.TotalCost);
            order.Tax = order.SubTotal * 0.05m; // 5% tax
            order.TotalAmount = order.SubTotal + order.Tax;
            order.OrderDate = DateTime.UtcNow;
            order.CreatedAt = DateTime.UtcNow;
            order.Status = PurchaseOrderStatus.Draft;

            await _purchaseOrderRepository.AddAsync(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task UpdateAsync(PurchaseOrder order)
        {
            var existing = await _purchaseOrderRepository.GetByIdAsync(order.Id);
            if (existing == null)
                throw new Exception("Purchase Order not found");

            if (existing.Status != PurchaseOrderStatus.Draft)
                throw new Exception("Only draft orders can be edited");

            existing.ExpectedDeliveryDate = order.ExpectedDeliveryDate;
            existing.Notes = order.Notes;

            _purchaseOrderRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var order = await _purchaseOrderRepository.GetByIdAsync(id);
            if (order == null)
                throw new Exception("Purchase Order not found");

            if (order.Status != PurchaseOrderStatus.Draft)
                throw new Exception("Only draft orders can be deleted");

            _purchaseOrderRepository.Delete(order);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Query Operations
        // ========================

        public async Task<IEnumerable<PurchaseOrder>> GetOrdersBySupplierAsync(int supplierId)
        {
            return await _purchaseOrderRepository.GetAllAsync(
                predicate: po => po.SupplierId == supplierId,
                include: q => q.Include(po => po.PurchaseOrderLines),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseOrder>> GetOrdersByStatusAsync(PurchaseOrderStatus status)
        {
            return await _purchaseOrderRepository.GetAllAsync(
                predicate: po => po.Status == status,
                include: q => q.Include(po => po.Supplier),
                orderBy: q => q.OrderByDescending(po => po.OrderDate),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseOrder>> GetPendingOrdersAsync()
        {
            return await _purchaseOrderRepository.GetAllAsync(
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
            return await _purchaseOrderRepository.FirstOrDefaultAsync(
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

            return await _purchaseOrderRepository.GetAllAsync(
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
            _purchaseOrderRepository.Update(order);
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

            _purchaseOrderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task<PurchaseOrder> UpdateOrderStatusAsync(int orderId, PurchaseOrderStatus status)
        {
            var order = await _purchaseOrderRepository.GetByIdAsync(orderId);
            if (order == null)
                throw new Exception("Purchase Order not found");

            order.Status = status;
            _purchaseOrderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        // ========================
        // Receiving Goods
        // ========================

        public async Task<GoodsReceiveNote> ReceiveGoodsAsync(int orderId, List<ReceiveItemDto> items, string receivedBy)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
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

            await _goodsReceiveNoteRepository.AddAsync(receiveNote);
            await _unitOfWork.SaveChangesAsync();

            decimal totalReceived = 0;

            foreach (var item in items)
            {
                var orderLine = order.PurchaseOrderLines.FirstOrDefault(l => l.ProductId == item.ProductId);
                if (orderLine == null)
                    throw new Exception($"Product ID {item.ProductId} not found in order");

                // Check if receiving more than ordered
                var newReceived = orderLine.ReceivedQuantity + item.Quantity;
                if (newReceived > orderLine.Quantity)
                    throw new Exception($"Cannot receive more than ordered quantity for product {orderLine.Product?.Name}");

                // Update received quantity
                orderLine.ReceivedQuantity = newReceived;
                _purchaseOrderLineRepository.Update(orderLine);

                // Create receive line
                var receiveLine = new GoodsReceiveLine
                {
                    GoodsReceiveNoteId = receiveNote.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    TotalCost = item.Quantity * item.UnitCost
                };
                await _goodsReceiveLineRepository.AddAsync(receiveLine);

                totalReceived += receiveLine.TotalCost;

                // Update Inventory
                await UpdateInventoryAsync(item.ProductId, item.Quantity);
            }

            // Update order status
            var allLinesReceived = order.PurchaseOrderLines.All(l => l.ReceivedQuantity >= l.Quantity);
            if (allLinesReceived)
            {
                order.Status = PurchaseOrderStatus.Completed;
            }
            else if (order.PurchaseOrderLines.Any(l => l.ReceivedQuantity > 0))
            {
                order.Status = PurchaseOrderStatus.PartiallyReceived;
            }

            _purchaseOrderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();

            return receiveNote;
        }

        public async Task<GoodsReceiveNote> GetReceiveNoteByIdAsync(int receiveNoteId)
        {
            return await _goodsReceiveNoteRepository.FirstOrDefaultAsync(
                predicate: grn => grn.Id == receiveNoteId,
                include: q => q
                    .Include(grn => grn.PurchaseOrder)
                    .Include(grn => grn.GoodsReceiveLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<GoodsReceiveNote>> GetReceiveNotesByOrderAsync(int orderId)
        {
            return await _goodsReceiveNoteRepository.GetAllAsync(
                predicate: grn => grn.PurchaseOrderId == orderId,
                include: q => q.Include(grn => grn.GoodsReceiveLines),
                orderBy: q => q.OrderByDescending(grn => grn.ReceiveDate),
                asNoTracking: true);
        }

        // ========================
        // Returns
        // ========================

        public async Task<PurchaseReturn> ReturnGoodsAsync(int orderId, List<ReturnItemDto> items, string reason)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
            if (order == null)
                throw new Exception("Purchase Order not found");

            // Create Purchase Return
            var purchaseReturn = new PurchaseReturn
            {
                PurchaseOrderId = orderId,
                ReturnDate = DateTime.UtcNow,
                Reason = reason,
                TotalAmount = 0
            };

            await _purchaseReturnRepository.AddAsync(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            decimal totalAmount = 0;

            foreach (var item in items)
            {
                // Validate return quantity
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
                await _purchaseReturnLineRepository.AddAsync(returnLine);
                totalAmount += returnLine.TotalCost;

                // Update Inventory (decrease stock)
                await UpdateInventoryAsync(item.ProductId, -item.Quantity);
            }

            purchaseReturn.TotalAmount = totalAmount;
            _purchaseReturnRepository.Update(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            return purchaseReturn;
        }

        public async Task<PurchaseReturn> GetReturnByIdAsync(int returnId)
        {
            return await _purchaseReturnRepository.FirstOrDefaultAsync(
                predicate: pr => pr.Id == returnId,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                    .Include(pr => pr.PurchaseReturnLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<PurchaseReturn>> GetReturnsByOrderAsync(int orderId)
        {
            return await _purchaseReturnRepository.GetAllAsync(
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
                return !await _purchaseOrderRepository.ExistsAsync(po => po.PONumber == poNumber && po.Id != excludeId.Value);
            }
            return !await _purchaseOrderRepository.ExistsAsync(po => po.PONumber == poNumber);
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

            // Calculate already returned quantity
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

            var orders = await _purchaseOrderRepository.GetAllAsync(
                predicate: predicate,
                asNoTracking: true);

            return orders.Sum(po => po.TotalAmount);
        }

        public async Task<Dictionary<string, int>> GetOrderStatusStatisticsAsync()
        {
            var orders = await _purchaseOrderRepository.GetAllAsync(asNoTracking: true);

            return orders
                .GroupBy(po => po.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<int, int>> GetMonthlyOrderCountAsync(int year)
        {
            var orders = await _purchaseOrderRepository.GetAllAsync(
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
            var lastOrder = await _purchaseOrderRepository.GetAllAsync(
                orderBy: q => q.OrderByDescending(po => po.Id),
                asNoTracking: true);

            var lastNumber = 0;
            if (lastOrder.Any())
            {
                var lastPONumber = lastOrder.First().PONumber;
                if (lastPONumber.Length >= 6)
                {
                    var numberPart = lastPONumber.Substring(3);
                    int.TryParse(numberPart, out lastNumber);
                }
            }

            var newNumber = lastNumber + 1;
            return $"PO-{DateTime.Now:yyyyMMdd}-{newNumber:D4}";
        }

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