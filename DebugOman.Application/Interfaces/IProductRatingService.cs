using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductRatingService
    {
        // Get Operations
        Task<double> GetAverageRatingAsync(int productId);
        Task<IEnumerable<ProductRating>> GetProductRatingsAsync(int productId);
        Task<RatingStatistics> GetRatingStatisticsAsync(int productId);

        // Add/Update/Delete Operations
        Task<bool> AddRatingAsync(int productId, int stars, string? comment);
        Task<bool> UpdateRatingAsync(int ratingId, int stars, string? comment);
        Task<bool> DeleteRatingAsync(int ratingId);
    }

    public class RatingStatistics
    {
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
        public int OneStarCount { get; set; }
        public int TwoStarCount { get; set; }
        public int ThreeStarCount { get; set; }
        public int FourStarCount { get; set; }
        public int FiveStarCount { get; set; }
    }
}