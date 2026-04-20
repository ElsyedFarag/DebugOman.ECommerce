using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Services
{
    public class ProductTagService : IProductTagService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductTagService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<string>> GetByProductIdAsync(int productId)
        {
            var tags = await _unitOfWork.Repository<ProductTag>().GetAllAsync(t => t.ProductId == productId, asNoTracking: true);
            return tags.Select(t => t.Tag);
        }

        public async Task<bool> AddTagAsync(int productId, string tag)
        {
            var productTag = new ProductTag { ProductId = productId, Tag = tag.ToLower().Trim() };
            await _unitOfWork.Repository<ProductTag>().AddAsync(productTag);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveTagAsync(int productId, string tag)
        {
            var productTag = await _unitOfWork.Repository<ProductTag>().FirstOrDefaultAsync(t => t.ProductId == productId && t.Tag == tag);
            if (productTag is not null)
            {
                _unitOfWork.Repository<ProductTag>().Delete(productTag);
                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            return false;
        }
    }
}
