using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductPricingService
    {
        Task<bool> ApplyDiscountAsync(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate);
        Task<bool> RemoveDiscountAsync(int productId);
        Task<decimal> GetDiscountedPriceAsync(int productId);
        Task<IEnumerable<ProductPriceHistory>> GetPriceHistoryAsync(int productId);
    }
}