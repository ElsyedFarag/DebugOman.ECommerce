using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<InventoryService> _logger;
        private readonly INotificationService _notificationService;

        public InventoryService(
            IUnitOfWork unitOfWork,
            ILogger<InventoryService> logger,
            INotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task<Inventory?> GetByProductIdAsync(int productId)
        {
            try
            {
                return await _unitOfWork.Repository<Inventory>()
                    .FirstOrDefaultAsync(i => i.ProductId == productId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting inventory for product ID: {ProductId}", productId);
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
                    inventory = new Inventory
                    {
                        ProductId = productId,
                        Quantity = quantity,
                        ReservedQuantity = 0,
                        SoldQuantity = 0,
                        MinimumStockThreshold = 5,
                        StockStatus = quantity > 0 ? StockStatus.InStock : StockStatus.OutOfStock,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    await _unitOfWork.Repository<Inventory>().AddAsync(inventory);
                }
                else
                {
                    var oldQuantity = inventory.Quantity;
                    inventory.Quantity = quantity;
                    inventory.StockStatus = GetStockStatus(quantity, inventory.ReservedQuantity, inventory.MinimumStockThreshold);
                    inventory.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Inventory>().Update(inventory);

                    // Check for low stock alert
                    if (oldQuantity > inventory.MinimumStockThreshold && inventory.AvailableQuantity <= inventory.MinimumStockThreshold)
                    {
                        //await _notificationService.SendLowStockAlertAsync(productId, inventory.AvailableQuantity, inventory.MinimumStockThreshold);
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> UpdateFullStockAsync(int productId, int quantity, int reservedQuantity, int minimumStockThreshold)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);
                var oldThreshold = 0;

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
                    await _unitOfWork.Repository<Inventory>().AddAsync(inventory);
                }
                else
                {
                    oldThreshold = inventory.MinimumStockThreshold;
                    inventory.Quantity = quantity;
                    inventory.ReservedQuantity = reservedQuantity;
                    inventory.MinimumStockThreshold = minimumStockThreshold;
                    inventory.StockStatus = GetStockStatus(quantity, reservedQuantity, minimumStockThreshold);
                    inventory.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Inventory>().Update(inventory);
                }

                await _unitOfWork.SaveChangesAsync();

                // Send alert if newly low stock
                if (oldThreshold != minimumStockThreshold && inventory.AvailableQuantity <= minimumStockThreshold && inventory.AvailableQuantity > 0)
                {
                    //await _notificationService.SendLowStockAlertAsync(productId, inventory.AvailableQuantity, minimumStockThreshold);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating full stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ReserveStockAsync(int productId, int quantity)
        {
            try
            {
                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero");

                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                if (inventory.AvailableQuantity < quantity)
                    throw new InvalidOperationException($"Insufficient stock. Available: {inventory.AvailableQuantity}, Requested: {quantity}");

                inventory.ReservedQuantity += quantity;
                inventory.StockStatus = GetStockStatus(inventory.Quantity, inventory.ReservedQuantity, inventory.MinimumStockThreshold);
                inventory.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Inventory>().Update(inventory);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reserving stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ReleaseReservedStockAsync(int productId, int quantity)
        {
            try
            {
                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero");

                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                if (inventory.ReservedQuantity < quantity)
                    throw new InvalidOperationException($"Cannot release more than reserved. Reserved: {inventory.ReservedQuantity}");

                inventory.ReservedQuantity -= quantity;
                inventory.StockStatus = GetStockStatus(inventory.Quantity, inventory.ReservedQuantity, inventory.MinimumStockThreshold);
                inventory.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Inventory>().Update(inventory);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing reserved stock for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ConfirmSaleAsync(int productId, int quantity)
        {
            try
            {
                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero");

                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null)
                    throw new InvalidOperationException("Inventory not found for this product");

                if (inventory.ReservedQuantity < quantity)
                    throw new InvalidOperationException($"Cannot confirm sale for more than reserved. Reserved: {inventory.ReservedQuantity}");

                inventory.ReservedQuantity -= quantity;
                inventory.SoldQuantity += quantity;
                inventory.Quantity -= quantity;
                inventory.StockStatus = GetStockStatus(inventory.Quantity, inventory.ReservedQuantity, inventory.MinimumStockThreshold);
                inventory.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Inventory>().Update(inventory);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming sale for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> UpdateStockStatusAsync(int productId)
        {
            try
            {
                var inventory = await GetByProductIdAsync(productId);
                if (inventory == null) return false;

                inventory.StockStatus = GetStockStatus(inventory.Quantity, inventory.ReservedQuantity, inventory.MinimumStockThreshold);
                inventory.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Inventory>().Update(inventory);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating stock status for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetLowStockProductsAsync(int threshold = 5)
        {
            try
            {
                return await _unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        i => i.AvailableQuantity <= (i.MinimumStockThreshold > 0 ? i.MinimumStockThreshold : threshold)
                             && i.AvailableQuantity > 0,
                        include: q => q.Include(i => i.Product),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting low stock products");
                throw;
            }
        }

        public async Task<IEnumerable<Inventory>> GetOutOfStockProductsAsync()
        {
            try
            {
                return await _unitOfWork.Repository<Inventory>()
                    .GetAllAsync(
                        i => i.AvailableQuantity <= 0,
                        include: q => q.Include(i => i.Product),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting out of stock products");
                throw;
            }
        }

        public async Task<bool> BulkUpdateStockAsync(Dictionary<int, int> stockUpdates)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var update in stockUpdates)
                {
                    await UpdateStockAsync(update.Key, update.Value);
                }

                await _unitOfWork.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error bulk updating stock");
                throw;
            }
        }

        public async Task<bool> BulkUpdateMinimumThresholdAsync(Dictionary<int, int> thresholdUpdates)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var update in thresholdUpdates)
                {
                    var inventory = await GetByProductIdAsync(update.Key);
                    if (inventory != null)
                    {
                        inventory.MinimumStockThreshold = update.Value;
                        inventory.StockStatus = GetStockStatus(inventory.Quantity, inventory.ReservedQuantity, update.Value);
                        _unitOfWork.Repository<Inventory>().Update(inventory);
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error bulk updating minimum thresholds");
                throw;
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
    }
}