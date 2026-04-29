using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IInventoryService
    {
        // Get Operations
        Task<Inventory?> GetByProductIdAsync(int productId);
        Task<IEnumerable<Inventory>> GetLowStockProductsAsync(int threshold = 5);
        Task<IEnumerable<Inventory>> GetOutOfStockProductsAsync();

        // Stock Update Operations
        Task<bool> UpdateStockAsync(int productId, int quantity);
        Task<bool> UpdateFullStockAsync(int productId, int quantity, int reservedQuantity, int minimumStockThreshold);

        // Reservation Operations
        Task<bool> ReserveStockAsync(int productId, int quantity);
        Task<bool> ReleaseReservedStockAsync(int productId, int quantity);
        Task<bool> ConfirmSaleAsync(int productId, int quantity);

        // Status Operations
        Task<bool> UpdateStockStatusAsync(int productId);

        // Bulk Operations
        Task<bool> BulkUpdateStockAsync(Dictionary<int, int> stockUpdates);
        Task<bool> BulkUpdateMinimumThresholdAsync(Dictionary<int, int> thresholdUpdates);
    }
}