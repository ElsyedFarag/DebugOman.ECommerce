using DebugOman.Application.DTOs;
using DebugOman.Application.Helpers.Builders;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class PurchaseOrderService : IPurchaseOrderService
    {
        private readonly ISupplierProductService _supplierProductService; // إضافة الخدمة
        private readonly IUnitOfWork _unitOfWork;

        public PurchaseOrderService(
            ISupplierProductService supplierProductService, // إضافة المعامل
            IUnitOfWork unitOfWork)
        {
            _supplierProductService = supplierProductService; // تعيين الخدمة
            _unitOfWork = unitOfWork;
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
                asNoTracking: true) ?? new();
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
            // Validate supplier exists
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(order.SupplierId);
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
        // Receiving Goods (Modified to use SupplierProductService)
        // ========================

        public async Task<GoodsReceiveNote> ReceiveGoodsAsync(int orderId, List<ReceiveItemDto> items, string receivedBy)
        {
            var order = await GetOrderWithDetailsAsync(orderId);
            if (order == null)
                throw new Exception("Purchase Order not found");

            if (order.Status != PurchaseOrderStatus.Ordered && order.Status != PurchaseOrderStatus.PartiallyReceived)
                throw new Exception("Only ordered or partially received orders can receive goods");

            // Get supplier product prices for verification
            var supplierProducts = await _supplierProductService.GetSupplierProductsAsync(order.SupplierId);
            var supplierPriceMap = supplierProducts.ToDictionary(sp => sp.ProductId, sp => sp.PurchasePrice);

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

                // Verify unit cost against supplier's purchase price
                if (supplierPriceMap.TryGetValue(item.ProductId, out var supplierPrice))
                {
                    // Allow small price variance (e.g., 5%)
                    var priceVariance = Math.Abs(item.UnitCost - supplierPrice) / supplierPrice;
                    if (priceVariance > 0.05m)
                    {
                        // Log warning but don't block - you can add logic here
                        Console.WriteLine($"Price variance detected for product {orderLine.Product?.Name}: Expected {supplierPrice:C}, Received {item.UnitCost:C}");
                    }
                }

                // Update received quantity
                orderLine.ReceivedQuantity = newReceived;
                _unitOfWork.Repository<PurchaseOrderLine>().Update(orderLine);

                // Create receive line
                var receiveLine = new GoodsReceiveLine
                {
                    GoodsReceiveNoteId = receiveNote.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    TotalCost = item.Quantity * item.UnitCost
                };
                await _unitOfWork.Repository<GoodsReceiveLine>().AddAsync(receiveLine);

                totalReceived += receiveLine.TotalCost;

                // Update Inventory with the purchase price (use the actual received price)
                await UpdateInventoryWithCostAsync(item.ProductId, item.Quantity, item.UnitCost);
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

            _unitOfWork.Repository<PurchaseOrder>().Update(order);
            await _unitOfWork.SaveChangesAsync();

            return receiveNote;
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

            await _unitOfWork.Repository<PurchaseReturn>().AddAsync(purchaseReturn);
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
                await _unitOfWork.Repository<PurchaseReturnLine>().AddAsync(returnLine);
                totalAmount += returnLine.TotalCost;

                // Update Inventory (decrease stock) - use the original cost
                await UpdateInventoryAsync(item.ProductId, -item.Quantity);
            }

            purchaseReturn.TotalAmount = totalAmount;
            _unitOfWork.Repository<PurchaseReturn>().Update(purchaseReturn);
            await _unitOfWork.SaveChangesAsync();

            return purchaseReturn;
        }

        public async Task<PurchaseReturn> GetReturnByIdAsync(int returnId)
        {
            return await _unitOfWork.Repository<PurchaseReturn>().FirstOrDefaultAsync(
                predicate: pr => pr.Id == returnId,
                include: q => q
                    .Include(pr => pr.PurchaseOrder)
                    .Include(pr => pr.PurchaseReturnLines)
                        .ThenInclude(line => line.Product),
                asNoTracking: true) ?? new();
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

        private async Task UpdateInventoryAsync(int productId, int quantityChange)
        {
            var inventory = await _unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(i => i.ProductId == productId);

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
                await _unitOfWork.Repository<Inventory>().AddAsync(inventory);
            }
            else
            {
                inventory.Quantity += quantityChange;
                if (inventory.Quantity < 0) inventory.Quantity = 0;

                inventory.StockStatus = inventory.Quantity <= 0 ? StockStatus.OutOfStock :
                                       inventory.IsLowStock ? StockStatus.LowStock : StockStatus.InStock;
                inventory.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Inventory>().Update(inventory);
            }

            await _unitOfWork.SaveChangesAsync();
        }

        // New method: Update inventory with cost tracking
        private async Task UpdateInventoryWithCostAsync(int productId, int quantityChange, decimal unitCost)
        {
            var inventory = await _unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(i => i.ProductId == productId);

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
                await _unitOfWork.Repository<Inventory>().AddAsync(inventory);
            }
            else
            {
                inventory.Quantity += quantityChange;
                if (inventory.Quantity < 0) inventory.Quantity = 0;

                inventory.StockStatus = inventory.Quantity <= 0 ? StockStatus.OutOfStock :
                                       inventory.IsLowStock ? StockStatus.LowStock : StockStatus.InStock;
                inventory.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Inventory>().Update(inventory);
            }

            // Optional: Track average cost in a separate table or field
            // You might want to add LastPurchaseCost field to Product or Inventory
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
            if (product != null && quantityChange > 0)
            {
                // You can add a LastPurchaseCost property to Product entity
                // product.LastPurchaseCost = unitCost;
                _unitOfWork.Repository<Product>().Update(product);
            }

            await _unitOfWork.SaveChangesAsync();
        }
    }
}