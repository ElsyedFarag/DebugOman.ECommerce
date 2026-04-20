using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly IUnitOfWork _unitOfWork;

        public InventoryService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Inventory?> GetByProductIdAsync(int productId)
            => await _unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(i => i.ProductId == productId);

        public async Task<bool> UpdateStockAsync(int productId, int quantity)
        {
            var inventory = await _unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(i => i.ProductId == productId);
            if (inventory is null)
            {
                inventory = new Inventory
                {
                    ProductId = productId,
                    Quantity = quantity,
                    ReservedQuantity = 0,
                    SoldQuantity = 0,
                    MinimumStockThreshold = 0,
                    StockStatus = quantity > 0 ? StockStatus.InStock : StockStatus.OutOfStock,
                    UpdatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<Inventory>().AddAsync(inventory);
            }
            else
            {
                inventory.Quantity = quantity;
                inventory.StockStatus = quantity > 0 ? StockStatus.InStock : StockStatus.OutOfStock;
                inventory.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.Repository<Inventory>().Update(inventory);
            }
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateFullStockAsync(int productId, int quantity, int reservedQuantity, int minimumStockThreshold)
        {
            var inventory = await _unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(i => i.ProductId == productId);
            if (inventory is null)
            {
                inventory = new Inventory
                {
                    ProductId = productId,
                    Quantity = quantity,
                    ReservedQuantity = reservedQuantity,
                    SoldQuantity = 0,
                    MinimumStockThreshold = minimumStockThreshold,
                    UpdatedAt = DateTime.UtcNow
                };
                inventory.StockStatus = quantity <= 0 ? StockStatus.OutOfStock :
                                       quantity - reservedQuantity <= minimumStockThreshold ? StockStatus.LowStock : StockStatus.InStock;
                await _unitOfWork.Repository<Inventory>().AddAsync(inventory);
            }
            else
            {
                inventory.Quantity = quantity;
                inventory.ReservedQuantity = reservedQuantity;
                inventory.MinimumStockThreshold = minimumStockThreshold;
                inventory.UpdatedAt = DateTime.UtcNow;
                inventory.StockStatus = quantity <= 0 ? StockStatus.OutOfStock :
                                       quantity - reservedQuantity <= minimumStockThreshold ? StockStatus.LowStock : StockStatus.InStock;
                _unitOfWork.Repository<Inventory>().Update(inventory);
            }
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task UpdateStockStatusAsync(int productId)
        {
            var inventory = await _unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(i => i.ProductId == productId);
            if (inventory is null) return;

            inventory.StockStatus = inventory.Quantity <= 0 ? StockStatus.OutOfStock :
                                   inventory.IsLowStock ? StockStatus.LowStock : StockStatus.InStock;
            inventory.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Inventory>().Update(inventory);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
