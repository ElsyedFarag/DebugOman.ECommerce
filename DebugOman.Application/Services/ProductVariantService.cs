using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Services
{
    public class ProductVariantService : IProductVariantService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductVariantService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ProductVariant?> GetByIdAsync(int variantId)
            => await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId);

        public async Task<IEnumerable<ProductVariant>> GetByProductIdAsync(int productId)
            => await _unitOfWork.Repository<ProductVariant>().GetAllAsync(v => v.ProductId == productId, asNoTracking: true);

        public async Task<ProductVariant> AddAsync(ProductVariant variant)
        {
            await _unitOfWork.Repository<ProductVariant>().AddAsync(variant);
            await _unitOfWork.SaveChangesAsync();
            return variant;
        }

        public async Task UpdateAsync(ProductVariant variant)
        {
            var existing = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variant.Id);
            if (existing is null) throw new Exception("Variant not found");
            existing.Sku = variant.Sku;
            existing.VariantName = variant.VariantName;
            existing.AttributesJson = variant.AttributesJson;
            existing.PriceAdjustment = variant.PriceAdjustment;
            existing.Quantity = variant.Quantity;
            existing.ImageUrl = variant.ImageUrl;
            _unitOfWork.Repository<ProductVariant>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int variantId)
        {
            var variant = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId);
            if (variant is not null)
            {
                _unitOfWork.Repository<ProductVariant>().Delete(variant);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}
