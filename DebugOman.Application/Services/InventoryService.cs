using DebugOman.Application.DTOs.Inventory;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;

namespace DebugOman.Application.Services
{
    public class InventoryService(
        IUnitOfWork unitOfWork,
        ILogger<InventoryService> logger,
        ICacheService cacheService,
        IInventoryNotificationService inventoryNotificationService) : IInventoryService
    {
        public async Task<Inventory?> GetByProductIdAsync(int productId)
        {
            try
            {
                var cacheKey = $"inventory_product_{productId}";
                var cached = await cacheService.GetAsync<Inventory>(cacheKey);

                if (cached != null)
                    return cached;

                var inventory = await unitOfWork.Repository<Inventory>()
                    .FirstOrDefaultAsync(
                        i => i.ProductId == productId,
                        include: q => q
                            .Include(i => i.Product)
                                .ThenInclude(p => p!.Category)
                            .Include(i => i.Product)
                                .ThenInclude(p => p!.Brand));

                if (inventory != null)
                    await cacheService.SetAsync(cacheKey, inventory, TimeSpan.FromMinutes(5));

                return inventory;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting inventory for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<Inventory?> GetByIdAsync(int id)
        {
            try
            {
                return await unitOfWork.Repository<Inventory>()
                    .FirstOrDefaultAsync(
                        i => i.Id == id,
                        include: q => q.Include(i => i.Product));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting inventory by ID: {Id}", id);
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetAllInventoriesAsync()
        {
            try
            {
                return await unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        include: q => q
                            .Include(i => i.Product)
                                .ThenInclude(p => p!.Brand)
                            .Include(i => i.Product)
                                .ThenInclude(p => p!.Category),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting all inventories");
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetInventoriesByStatusAsync(StockStatus status)
        {
            try
            {
                return await unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        predicate: i => i.StockStatus == status,
                        include: q => q.Include(i => i.Product),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting inventories by status: {Status}", status);
                throw;
            }
        }

        public async Task<Inventory> CreateOrUpdateInventoryAsync(int productId, int quantity, int minimumStockThreshold = 5)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);

                if (inventory == null)
                {
                    var product = await unitOfWork.Repository<Product>().GetByIdAsync(productId);
                    if (product == null)
                        throw new InvalidOperationException($"Product with ID {productId} not found");

                    inventory = new Inventory
                    {
                        ProductId = productId,
                        Product = product,
                        Quantity = Math.Max(0, quantity),
                        ReservedQuantity = 0,
                        SoldQuantity = 0,
                        MinimumStockThreshold = minimumStockThreshold,
                        StockStatus = quantity > 0 ? StockStatus.InStock : StockStatus.OutOfStock,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    await unitOfWork.Repository<Inventory>().AddAsync(inventory);
                    await unitOfWork.SaveChangesAsync();
                    await InvalidateInventoryCache(productId);
                }
                else
                {
                    var oldQuantity = inventory.Quantity;
                    inventory.Quantity = Math.Max(0, quantity);
                    inventory.MinimumStockThreshold = minimumStockThreshold;
                    inventory.UpdateStockStatus();
                    inventory.UpdatedAt = DateTime.UtcNow;

                    unitOfWork.Repository<Inventory>().Update(inventory);

                    await LogInventoryMovementAsync(
                        productId,
                        quantity - oldQuantity,
                        "stock_update",
                        $"Stock updated from {oldQuantity} to {quantity}");

                    await unitOfWork.SaveChangesAsync();
                    await InvalidateInventoryCache(productId);

                    // إشعارات بعد التحديث
                    if (inventory.IsOutOfStock)
                        await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
                    else if (inventory.IsLowStock)
                        await inventoryNotificationService.NotifyLowStockAsync(inventory);
                    else if (oldQuantity == 0 && inventory.Quantity > 0)
                        await inventoryNotificationService.NotifyStockRestoredAsync(inventory, quantity);
                }

                return inventory;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating/updating inventory for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> UpdateStockAsync(int productId, int quantity)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);

                if (inventory == null)
                {
                    await CreateOrUpdateInventoryAsync(productId, quantity);
                }
                else
                {
                    var oldQuantity = inventory.Quantity;
                    inventory.Quantity = Math.Max(0, quantity);
                    inventory.UpdateStockStatus();
                    inventory.UpdatedAt = DateTime.UtcNow;

                    unitOfWork.Repository<Inventory>().Update(inventory);

                    await LogInventoryMovementAsync(
                        productId,
                        quantity - oldQuantity,
                        "direct_update",
                        $"Direct stock update from {oldQuantity} to {quantity}");

                    await unitOfWork.SaveChangesAsync();
                    await InvalidateInventoryCache(productId);

                    // إشعارات بعد التحديث المباشر
                    if (inventory.IsOutOfStock)
                        await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
                    else if (inventory.IsLowStock)
                        await inventoryNotificationService.NotifyLowStockAsync(inventory);
                    else if (oldQuantity == 0 && inventory.Quantity > 0)
                        await inventoryNotificationService.NotifyStockRestoredAsync(inventory, quantity - oldQuantity);
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> AdjustStockAsync(int productId, int adjustmentQuantity, string reason)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);

                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                var newQuantity = inventory.Quantity + adjustmentQuantity;

                if (newQuantity < 0)
                    throw new InvalidOperationException($"Cannot adjust stock: would result in negative quantity ({newQuantity})");

                var oldQuantity = inventory.Quantity;
                inventory.Quantity = newQuantity;
                inventory.UpdateStockStatus();
                inventory.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Inventory>().Update(inventory);

                await LogInventoryMovementAsync(
                    productId,
                    adjustmentQuantity,
                    "adjustment",
                    $"Stock adjustment: {reason}. Change: {adjustmentQuantity:+0;-#}");

                await unitOfWork.SaveChangesAsync();
                await InvalidateInventoryCache(productId);

                // إشعارات بعد التعديل
                if (inventory.IsOutOfStock)
                    await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
                else if (inventory.IsLowStock)
                    await inventoryNotificationService.NotifyLowStockAsync(inventory);
                else if (oldQuantity == 0 && inventory.Quantity > 0)
                    await inventoryNotificationService.NotifyStockRestoredAsync(inventory, adjustmentQuantity);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error adjusting stock for product ID: {ProductId}, Adjustment: {Adjustment}",
                    productId, adjustmentQuantity);
                throw;
            }
        }

        public async Task<bool> SetMinimumStockThresholdAsync(int productId, int threshold)
        {
            try
            {
                if (threshold < 0)
                    throw new ArgumentException("Threshold cannot be negative");

                var inventory = await GetByProductIdAsync(productId);

                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                inventory.MinimumStockThreshold = threshold;
                inventory.UpdateStockStatus();
                inventory.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Inventory>().Update(inventory);
                await unitOfWork.SaveChangesAsync();
                await InvalidateInventoryCache(productId);

                // إشعار إذا أصبح المخزون منخفضاً بسبب تغيير الحد الأدنى
                if (inventory.IsLowStock)
                    await inventoryNotificationService.NotifyLowStockAsync(inventory);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error setting minimum stock threshold for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ReserveStockAsync(int productId, int quantity, string reference)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero");

                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                if (inventory.AvailableQuantity < quantity)
                    throw new InvalidOperationException(
                        $"Insufficient stock. Available: {inventory.AvailableQuantity}, Requested: {quantity}");

                inventory.ReservedQuantity += quantity;
                inventory.UpdateStockStatus();
                inventory.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Inventory>().Update(inventory);

                var reservation = await LogInventoryReservationAsync(productId, quantity, reference, "reserve");

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await InvalidateInventoryCache(productId);

                // إشعار الحجز
                await inventoryNotificationService.NotifyReservationCreatedAsync(reservation, "system");

                // إشعار إذا أصبح المخزون منخفضاً بعد الحجز
                if (inventory.IsLowStock)
                    await inventoryNotificationService.NotifyLowStockAsync(inventory);
                else if (inventory.IsOutOfStock)
                    await inventoryNotificationService.NotifyOutOfStockAsync(inventory);

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error reserving stock for product ID: {ProductId}, Quantity: {Quantity}, Reference: {Reference}",
                    productId, quantity, reference);
                throw;
            }
        }

        public async Task<bool> ReleaseReservedStockAsync(int productId, int quantity, string reference)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero");

                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                if (inventory.ReservedQuantity < quantity)
                    throw new InvalidOperationException(
                        $"Cannot release more than reserved. Reserved: {inventory.ReservedQuantity}");

                inventory.ReservedQuantity -= quantity;
                inventory.UpdateStockStatus();
                inventory.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Inventory>().Update(inventory);

                var reservation = await LogInventoryReservationAsync(productId, quantity, reference, "release");

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await InvalidateInventoryCache(productId);

                // إشعار الإفراج عن الحجز
                await inventoryNotificationService.NotifyReservationReleasedAsync(reservation, "system");

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error releasing reserved stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ConfirmSaleAsync(int productId, int quantity, string orderReference)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero");

                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                if (inventory.ReservedQuantity < quantity)
                    throw new InvalidOperationException(
                        $"Cannot confirm sale for more than reserved. Reserved: {inventory.ReservedQuantity}");

                inventory.ReservedQuantity -= quantity;
                inventory.SoldQuantity += quantity;
                inventory.Quantity -= quantity;
                inventory.UpdateStockStatus();
                inventory.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Inventory>().Update(inventory);

                var sale = await LogInventorySaleAsync(productId, quantity, orderReference);

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await InvalidateInventoryCache(productId);

                // إشعار تأكيد البيع
                await inventoryNotificationService.NotifySaleConfirmedAsync(sale, "system");

                // إشعار حالة المخزون بعد البيع
                if (inventory.IsOutOfStock)
                    await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
                else if (inventory.IsLowStock)
                    await inventoryNotificationService.NotifyLowStockAsync(inventory);

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error confirming sale for product ID: {ProductId}, Order: {OrderReference}",
                    productId, orderReference);
                throw;
            }
        }

        public async Task<bool> CancelReservationAsync(int productId, int quantity, string reference)
        {
            return await ReleaseReservedStockAsync(productId, quantity, reference);
        }

        public async Task<bool> BulkUpdateStockAsync(Dictionary<int, int> stockUpdates)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                foreach (var update in stockUpdates)
                    await UpdateStockAsync(update.Key, update.Value);

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error bulk updating stock");
                throw;
            }
        }

        public async Task<bool> BulkUpdateThresholdsAsync(Dictionary<int, int> thresholdUpdates)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                foreach (var update in thresholdUpdates)
                    await SetMinimumStockThresholdAsync(update.Key, update.Value);

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error bulk updating thresholds");
                throw;
            }
        }

        public async Task<bool> BulkAdjustStockAsync(Dictionary<int, int> adjustments, string reason)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                foreach (var adjustment in adjustments)
                    await AdjustStockAsync(adjustment.Key, adjustment.Value, reason);

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error bulk adjusting stock");
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetLowStockProductsAsync(int? threshold = null)
        {
            try
            {
                var actualThreshold = threshold ?? 5;

                return await unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        predicate: i => (i.Quantity - i.ReservedQuantity) <= (i.MinimumStockThreshold > 0 ? i.MinimumStockThreshold : actualThreshold)
                                     && (i.Quantity - i.ReservedQuantity) > 0,
                        include: q => q
                            .Include(i => i.Product)
                                .ThenInclude(p => p!.Brand)
                            .Include(i => i.Product)
                                .ThenInclude(p => p!.Category),
                        orderBy: q => q.OrderBy(i => i.Quantity - i.ReservedQuantity),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting low stock products");
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetOutOfStockProductsAsync()
        {
            try
            {
                return await unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        predicate: i => (i.Quantity - i.ReservedQuantity) <= 0,
                        include: q => q
                            .Include(i => i.Product)
                            .ThenInclude(p => p!.Brand),
                        orderBy: q => q.OrderBy(i => i.Product != null ? i.Product.Name : string.Empty),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting out of stock products");
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetOverStockedProductsAsync(int overstockThreshold = 100)
        {
            try
            {
                return await unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        predicate: i => (i.Quantity - i.ReservedQuantity) > overstockThreshold,
                        include: q => q.Include(i => i.Product),
                        orderBy: q => q.OrderByDescending(i => i.Quantity - i.ReservedQuantity),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting overstocked products");
                throw;
            }
        }

        public async Task<bool> UpdateFullStockAsync(int productId, int quantity, int reservedQuantity, int minimumStockThreshold)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);
                var oldQuantity = 0;

                if (inventory == null)
                {
                    inventory = new Inventory
                    {
                        ProductId = productId,
                        Quantity = quantity,
                        ReservedQuantity = reservedQuantity,
                        SoldQuantity = 0,
                        MinimumStockThreshold = minimumStockThreshold,
                        StockStatus = GetStockStatus(quantity, reservedQuantity, minimumStockThreshold),
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    await unitOfWork.Repository<Inventory>().AddAsync(inventory);
                }
                else
                {
                    oldQuantity = inventory.Quantity;
                    inventory.Quantity = quantity;
                    inventory.ReservedQuantity = reservedQuantity;
                    inventory.MinimumStockThreshold = minimumStockThreshold;
                    inventory.UpdateStockStatus();
                    inventory.UpdatedAt = DateTime.UtcNow;
                    unitOfWork.Repository<Inventory>().Update(inventory);
                }

                await unitOfWork.SaveChangesAsync();
                await InvalidateInventoryCache(productId);

                // إشعارات بعد التحديث الكامل
                if (inventory.IsOutOfStock)
                    await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
                else if (inventory.IsLowStock)
                    await inventoryNotificationService.NotifyLowStockAsync(inventory);
                else if (oldQuantity == 0 && inventory.Quantity > 0)
                    await inventoryNotificationService.NotifyStockRestoredAsync(inventory, quantity);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating full stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<InventorySummaryDto> GetInventorySummaryAsync()
        {
            try
            {
                var allInventories = await unitOfWork.Repository<Inventory>()
                    .GetAllAsync(include: q => q.Include(i => i.Product), asNoTracking: true);

                return new InventorySummaryDto
                {
                    TotalProducts = allInventories.Count(),
                    TotalQuantity = allInventories.Sum(i => i.Quantity),
                    TotalReservedQuantity = allInventories.Sum(i => i.ReservedQuantity),
                    TotalSoldQuantity = allInventories.Sum(i => i.SoldQuantity),
                    TotalAvailableQuantity = allInventories.Sum(i => i.AvailableQuantity),
                    LowStockCount = allInventories.Count(i => i.IsLowStock),
                    OutOfStockCount = allInventories.Count(i => i.IsOutOfStock),
                    InStockCount = allInventories.Count(i => !i.IsLowStock && !i.IsOutOfStock),
                    TotalValue = allInventories.Sum(i => i.Product != null ? i.Quantity * i.Product.Price : 0),
                    LastUpdated = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting inventory summary");
                throw;
            }
        }

        public async Task<IEnumerable<InventoryMovementDto>> GetInventoryMovementHistoryAsync(
            int productId, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                var query = unitOfWork.Repository<InventoryMovement>()
                    .Query()
                    .Where(m => m.ProductId == productId);

                if (startDate.HasValue)
                    query = query.Where(m => m.MovementDate >= startDate.Value);

                if (endDate.HasValue)
                    query = query.Where(m => m.MovementDate <= endDate.Value);

                var movements = await query
                    .OrderByDescending(m => m.MovementDate)
                    .Take(500)
                    .ToListAsync();

                return movements.Select(m => new InventoryMovementDto
                {
                    Id = m.Id,
                    ProductId = m.ProductId,
                    Quantity = m.Quantity,
                    MovementType = m.MovementType,
                    Reference = m.Reference,
                    Reason = m.Reason,
                    MovementDate = m.MovementDate,
                    CreatedBy = m.CreatedBy
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting inventory movement history for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ValidateStockAvailabilityAsync(int productId, int requestedQuantity)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);
                return inventory != null && inventory.AvailableQuantity >= requestedQuantity;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error validating stock availability for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<StockAvailabilityDto> CheckStockAvailabilityAsync(int productId, int requestedQuantity)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);

                if (inventory == null)
                {
                    return new StockAvailabilityDto
                    {
                        IsAvailable = false,
                        AvailableQuantity = 0,
                        RequestedQuantity = requestedQuantity,
                        ShortageQuantity = requestedQuantity,
                        StockStatus = StockStatus.OutOfStock,
                        MinimumStockThreshold = 0
                    };
                }

                var isAvailable = inventory.AvailableQuantity >= requestedQuantity;

                return new StockAvailabilityDto
                {
                    IsAvailable = isAvailable,
                    AvailableQuantity = inventory.AvailableQuantity,
                    RequestedQuantity = requestedQuantity,
                    ShortageQuantity = isAvailable ? 0 : requestedQuantity - inventory.AvailableQuantity,
                    StockStatus = inventory.StockStatus,
                    MinimumStockThreshold = inventory.MinimumStockThreshold
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error checking stock availability for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> RecalculateInventoryAsync(int productId)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    return false;

                var totalReserved = await unitOfWork.Repository<InventoryReservation>()
                    .Where(r => r.ProductId == productId && !r.IsExpired && !r.IsReleased)
                    .SumAsync(r => r.Quantity);

                var totalSold = await unitOfWork.Repository<OrderLine>()
                    .Where(o => o.ProductId == productId && o.Order.Status == OrderStatus.Completed)
                    .SumAsync(o => o.Quantity);

                if (inventory.ReservedQuantity != totalReserved)
                {
                    logger.LogWarning("Reserved quantity mismatch for product {ProductId}. Expected: {Expected}, Actual: {Actual}. Correcting...",
                        productId, totalReserved, inventory.ReservedQuantity);
                    inventory.ReservedQuantity = totalReserved;
                }

                if (inventory.SoldQuantity != totalSold)
                {
                    logger.LogWarning("Sold quantity mismatch for product {ProductId}. Expected: {Expected}, Actual: {Actual}. Correcting...",
                        productId, totalSold, inventory.SoldQuantity);
                    inventory.SoldQuantity = totalSold;
                }

                inventory.UpdateStockStatus();
                inventory.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Inventory>().Update(inventory);
                await unitOfWork.SaveChangesAsync();
                await InvalidateInventoryCache(productId);

                // إشعارات بعد إعادة الحساب
                if (inventory.IsOutOfStock)
                    await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
                else if (inventory.IsLowStock)
                    await inventoryNotificationService.NotifyLowStockAsync(inventory);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error recalculating inventory for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> SyncInventoryWithSupplierAsync(int productId)
        {
            try
            {
                logger.LogInformation("Syncing inventory for product {ProductId} with supplier", productId);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error syncing inventory with supplier for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> GenerateReorderSuggestionsAsync()
        {
            try
            {
                var lowStockProducts = (await GetLowStockProductsAsync()).ToList();

                foreach (var inventory in lowStockProducts)
                {
                    var suggestedOrderQuantity = inventory.MinimumStockThreshold * 2 - inventory.AvailableQuantity;

                    if (suggestedOrderQuantity > 0)
                    {
                        logger.LogInformation("Reorder suggestion for product {ProductId}: Order {Quantity} units",
                            inventory.ProductId, suggestedOrderQuantity);
                    }
                }

                // إشعار جماعي بالمنتجات المنخفضة التي تحتاج إعادة طلب
                if (lowStockProducts.Any())
                    await inventoryNotificationService.NotifyBulkLowStockAsync(lowStockProducts);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error generating reorder suggestions");
                throw;
            }
        }

        public async Task<byte[]> ExportInventoryReportAsync(InventoryReportFilter filter)
        {
            try
            {
                var query = unitOfWork.Repository<Inventory>()
                    .Query()
                    .Include(i => i.Product)
                        .ThenInclude(p => p!.Brand)
                    .Include(i => i.Product)
                        .ThenInclude(p => p!.Category)
                    .AsNoTracking();

                if (filter.StockStatus.HasValue)
                    query = query.Where(i => i.StockStatus == filter.StockStatus.Value);

                if (filter.CategoryId.HasValue)
                    query = query.Where(i => i.Product != null && i.Product.CategoryId == filter.CategoryId.Value);

                if (filter.BrandId.HasValue)
                    query = query.Where(i => i.Product != null && i.Product.BrandId == filter.BrandId.Value);

                if (filter.MinStock.HasValue)
                    query = query.Where(i => i.AvailableQuantity >= filter.MinStock.Value);

                if (filter.MaxStock.HasValue)
                    query = query.Where(i => i.AvailableQuantity <= filter.MaxStock.Value);

                var inventories = await query.ToListAsync();

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Inventory Report");

                worksheet.Cells[1, 1].Value = "Product ID";
                worksheet.Cells[1, 2].Value = "SKU";
                worksheet.Cells[1, 3].Value = "Product Name";
                worksheet.Cells[1, 4].Value = "Brand";
                worksheet.Cells[1, 5].Value = "Category";
                worksheet.Cells[1, 6].Value = "Quantity";
                worksheet.Cells[1, 7].Value = "Reserved";
                worksheet.Cells[1, 8].Value = "Available";
                worksheet.Cells[1, 9].Value = "Sold";
                worksheet.Cells[1, 10].Value = "Min Threshold";
                worksheet.Cells[1, 11].Value = "Status";
                worksheet.Cells[1, 12].Value = "Stock Value";

                using (var range = worksheet.Cells[1, 1, 1, 12])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                int row = 2;
                foreach (var inventory in inventories)
                {
                    worksheet.Cells[row, 1].Value = inventory.ProductId;
                    worksheet.Cells[row, 2].Value = inventory.Product?.Sku;
                    worksheet.Cells[row, 3].Value = inventory.Product?.Name;
                    worksheet.Cells[row, 4].Value = inventory.Product?.Brand?.Name;
                    worksheet.Cells[row, 5].Value = inventory.Product?.Category?.Name;
                    worksheet.Cells[row, 6].Value = inventory.Quantity;
                    worksheet.Cells[row, 7].Value = inventory.ReservedQuantity;
                    worksheet.Cells[row, 8].Value = inventory.AvailableQuantity;
                    worksheet.Cells[row, 9].Value = inventory.SoldQuantity;
                    worksheet.Cells[row, 10].Value = inventory.MinimumStockThreshold;
                    worksheet.Cells[row, 11].Value = inventory.StockStatus.ToString();
                    worksheet.Cells[row, 12].Value = inventory.Product != null ? inventory.Quantity * inventory.Product.Price : 0;
                    worksheet.Cells[row, 12].Style.Numberformat.Format = "0.00";
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                return await Task.FromResult(package.GetAsByteArray());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting inventory report");
                throw;
            }
        }

        public async Task<byte[]> ExportLowStockReportAsync()
        {
            try
            {
                var lowStockProducts = await GetLowStockProductsAsync();

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Low Stock Report");

                worksheet.Cells[1, 1].Value = "Product ID";
                worksheet.Cells[1, 2].Value = "SKU";
                worksheet.Cells[1, 3].Value = "Product Name";
                worksheet.Cells[1, 4].Value = "Available Stock";
                worksheet.Cells[1, 5].Value = "Min Threshold";
                worksheet.Cells[1, 6].Value = "Suggested Order";
                worksheet.Cells[1, 7].Value = "Status";

                using (var range = worksheet.Cells[1, 1, 1, 7])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightSalmon);
                }

                int row = 2;
                foreach (var inventory in lowStockProducts)
                {
                    var suggestedOrder = inventory.MinimumStockThreshold * 2 - inventory.AvailableQuantity;

                    worksheet.Cells[row, 1].Value = inventory.ProductId;
                    worksheet.Cells[row, 2].Value = inventory.Product?.Sku;
                    worksheet.Cells[row, 3].Value = inventory.Product?.Name;
                    worksheet.Cells[row, 4].Value = inventory.AvailableQuantity;
                    worksheet.Cells[row, 5].Value = inventory.MinimumStockThreshold;
                    worksheet.Cells[row, 6].Value = suggestedOrder > 0 ? suggestedOrder : 0;
                    worksheet.Cells[row, 7].Value = "CRITICAL - Order Soon";
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                return await Task.FromResult(package.GetAsByteArray());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting low stock report");
                throw;
            }
        }

        #region Private Methods

        private async Task LogInventoryMovementAsync(int productId, int quantity, string movementType, string reason)
        {
            try
            {
                var movement = new InventoryMovement
                {
                    ProductId = productId,
                    Quantity = quantity,
                    MovementType = movementType,
                    Reason = reason,
                    MovementDate = DateTime.UtcNow,
                    CreatedBy = "System"
                };

                await unitOfWork.Repository<InventoryMovement>().AddAsync(movement);

                // إشعار حركة المخزون
                await inventoryNotificationService.NotifyInventoryMovementAsync(movement, "system");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error logging inventory movement");
            }
        }

        private async Task<InventoryReservation> LogInventoryReservationAsync(
            int productId, int quantity, string reference, string action)
        {
            var reservation = new InventoryReservation
            {
                ProductId = productId,
                Quantity = quantity,
                Reference = reference,
                Action = action,
                ReservationDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddHours(24),
                IsReleased = action == "release",
                ReleasedAt = action == "release" ? DateTime.UtcNow : null
            };

            await unitOfWork.Repository<InventoryReservation>().AddAsync(reservation);
            return reservation;
        }

        private async Task<InventorySale> LogInventorySaleAsync(int productId, int quantity, string orderReference)
        {
            var sale = new InventorySale
            {
                ProductId = productId,
                Quantity = quantity,
                OrderReference = orderReference,
                SaleDate = DateTime.UtcNow
            };

            await unitOfWork.Repository<InventorySale>().AddAsync(sale);
            return sale;
        }

        private async Task InvalidateInventoryCache(int productId)
        {
            try
            {
                await cacheService.RemoveAsync($"inventory_product_{productId}");
                await cacheService.RemoveAsync($"product_{productId}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error invalidating inventory cache for product ID: {ProductId}", productId);
            }
        }

        private StockStatus GetStockStatus(int quantity, int reservedQuantity, int minimumStockThreshold)
        {
            var available = quantity - reservedQuantity;

            if (available <= 0)
                return StockStatus.OutOfStock;

            if (available <= minimumStockThreshold)
                return StockStatus.LowStock;

            return StockStatus.InStock;
        }

        #endregion
    }
}