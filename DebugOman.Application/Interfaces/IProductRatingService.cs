using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductRatingService
    {
        // Get Operations
        Task<double> GetAverageRatingAsync(int productId);
        Task<IEnumerable<ProductRating>> GetProductRatingsAsync(int productId);
        Task<RatingStatistics> GetRatingStatisticsAsync(int productId);
        Task<ProductRating> GetRatingByIdAsync(int ratingId);

        // Add/Update/Delete Operations
        Task<bool> AddRatingAsync(int productId, int stars, string? comment);
        Task<bool> UpdateRatingAsync(int ratingId, int stars, string? comment);
        Task<bool> DeleteRatingAsync(int ratingId);
    }

}