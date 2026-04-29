using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductVariantService
    {
        // Get Operations
        Task<ProductVariantViewModel?> GetByIdAsync(int variantId);
        Task<IEnumerable<ProductVariantViewModel>> GetByProductIdAsync(int productId);

        // Add/Update/Delete Operations
        Task<ProductVariant> AddAsync(CreateVariantViewModel model);
        Task UpdateAsync(ProductVariant variant);
        Task DeleteAsync(int variantId);

        // Stock Operations
        Task<(bool IsValid, string? Message)> CheckVariantSkuAsync(string sku, int productId, int? excludeVariantId = null);
        Task<bool> UpdateStockAsync(int variantId, int quantity);
        Task<bool> BulkUpdateStockAsync(Dictionary<int, int> stockUpdates);
    }
}