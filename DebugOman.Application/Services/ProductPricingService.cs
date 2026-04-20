using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Services
{
    public class ProductPricingService : IProductPricingService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductPricingService(
            IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> ApplyDiscountAsync(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
            if (product is null) return false;

            var discountedPrice = product.Price - product.Price * discountPercentage / 100;
            var priceHistory = new ProductPriceHistory
            {
                ProductId = productId,
                OldPrice = product.Price,
                NewPrice = discountedPrice,
                ChangedAt = DateTime.UtcNow
            };
            await _unitOfWork.Repository<ProductPriceHistory>().AddAsync(priceHistory);

            product.DiscountPercentage = discountPercentage;
            product.DiscountStartDate = startDate ?? DateTime.UtcNow;
            product.DiscountEndDate = endDate;
            product.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveDiscountAsync(int productId)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
            if (product is null) return false;

            product.DiscountPercentage = 0;
            product.DiscountStartDate = null;
            product.DiscountEndDate = null;
            product.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<decimal> GetDiscountedPriceAsync(int productId)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
            return product is null ? 0 : product.GetDiscountedPrice();
        }

        public async Task<IEnumerable<ProductPriceHistory>> GetPriceHistoryAsync(int productId)
            => await _unitOfWork.Repository<ProductPriceHistory>().GetAllAsync(h => h.ProductId == productId, q => q.OrderByDescending(h => h.ChangedAt), asNoTracking: true);
    }
}