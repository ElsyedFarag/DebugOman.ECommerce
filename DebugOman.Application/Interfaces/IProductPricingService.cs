using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductPricingService
    {
        // Discount Operations
        Task<bool> ApplyDiscountAsync(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate);
        Task<bool> RemoveDiscountAsync(int productId);
        Task<decimal> GetDiscountedPriceAsync(int productId);

        // Price History
        Task<IEnumerable<ProductPriceHistory>> GetPriceHistoryAsync(int productId);
        Task<bool> UpdatePriceAsync(int productId, decimal newPrice, string? reason = null);

        // Bulk Price Operations
        Task<bool> ApplyBulkDiscountAsync(IEnumerable<int> productIds, decimal discountPercentage, DateTime? startDate, DateTime? endDate);
        Task<bool> UpdateBulkPricesAsync(Dictionary<int, decimal> priceUpdates, string? reason = null);
    }
}