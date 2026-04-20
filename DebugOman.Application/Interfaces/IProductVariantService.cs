using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductVariantService
    {
        Task<ProductVariant?> GetByIdAsync(int variantId);
        Task<IEnumerable<ProductVariant>> GetByProductIdAsync(int productId);
        Task<ProductVariant> AddAsync(ProductVariant variant);
        Task UpdateAsync(ProductVariant variant);
        Task DeleteAsync(int variantId);
    }
}
