using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductRatingService
    {
        Task<double> GetAverageRatingAsync(int productId);
        Task<bool> AddRatingAsync(int productId, int stars, string? comment);
        Task<IEnumerable<ProductRating>> GetProductRatingsAsync(int productId);
    }
}
