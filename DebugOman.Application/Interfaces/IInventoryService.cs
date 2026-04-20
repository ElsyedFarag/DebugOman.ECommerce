using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IInventoryService
    {
        Task<Inventory?> GetByProductIdAsync(int productId);
        Task<bool> UpdateStockAsync(int productId, int quantity);
        Task<bool> UpdateFullStockAsync(int productId, int quantity, int reservedQuantity, int minimumStockThreshold);
        Task UpdateStockStatusAsync(int productId);
    }
}
