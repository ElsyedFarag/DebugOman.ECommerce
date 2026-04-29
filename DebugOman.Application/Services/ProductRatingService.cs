using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class ProductRatingService : IProductRatingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ProductRatingService> _logger;

        public ProductRatingService(
            IUnitOfWork unitOfWork,
            ILogger<ProductRatingService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<double> GetAverageRatingAsync(int productId)
        {
            try
            {
                var ratings = await _unitOfWork.Repository<ProductRating>()
                    .GetAllAsync(r => r.ProductId == productId, asNoTracking: true);

                return !ratings.Any() ? 0 : ratings.Average(r => r.Stars);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting average rating for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<ProductRating>> GetProductRatingsAsync(int productId)
        {
            try
            {
                return await _unitOfWork.Repository<ProductRating>()
                    .GetAllAsync(
                        r => r.ProductId == productId,
                        q => q.OrderByDescending(r => r.CreatedAt),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ratings for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<RatingStatistics> GetRatingStatisticsAsync(int productId)
        {
            try
            {
                var ratings = await _unitOfWork.Repository<ProductRating>()
                    .GetAllAsync(r => r.ProductId == productId, asNoTracking: true);

                var statistics = new RatingStatistics
                {
                    TotalRatings = ratings.Count(),
                    OneStarCount = ratings.Count(r => r.Stars == 1),
                    TwoStarCount = ratings.Count(r => r.Stars == 2),
                    ThreeStarCount = ratings.Count(r => r.Stars == 3),
                    FourStarCount = ratings.Count(r => r.Stars == 4),
                    FiveStarCount = ratings.Count(r => r.Stars == 5)
                };

                statistics.AverageRating = statistics.TotalRatings > 0
                    ? (double)(statistics.OneStarCount * 1 +
                               statistics.TwoStarCount * 2 +
                               statistics.ThreeStarCount * 3 +
                               statistics.FourStarCount * 4 +
                               statistics.FiveStarCount * 5) / statistics.TotalRatings
                    : 0;

                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting rating statistics for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> AddRatingAsync(int productId, int stars, string? comment, string? reviewerName = null)
        {
            try
            {
                if (stars < 1 || stars > 5)
                    throw new ArgumentException("Stars must be between 1 and 5");

                var rating = new ProductRating
                {
                    ProductId = productId,
                    Stars = stars,
                    Comment = comment,
                    ReviewerName = reviewerName,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<ProductRating>().AddAsync(rating);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding rating for product ID: {ProductId}", productId);
                throw;
            }
        }
        public async Task<ProductRating> GetRatingByIdAsync(int ratingId)
        {
            var rating = await _unitOfWork.Repository<ProductRating>().GetByIdAsync(ratingId);
            return rating ?? new ProductRating();
        }
        public async Task<bool> DeleteRatingAsync(int ratingId)
        {
            try
            {
                var rating = await _unitOfWork.Repository<ProductRating>().GetByIdAsync(ratingId);
                if (rating == null) return false;

                _unitOfWork.Repository<ProductRating>().Delete(rating);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting rating ID: {RatingId}", ratingId);
                throw;
            }
        }

        public async Task<bool> UpdateRatingAsync(int ratingId, int stars, string? comment)
        {
            try
            {
                var rating = await _unitOfWork.Repository<ProductRating>().GetByIdAsync(ratingId);
                if (rating == null) return false;

                rating.Stars = stars;
                rating.Comment = comment;

                _unitOfWork.Repository<ProductRating>().Update(rating);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating rating ID: {RatingId}", ratingId);
                throw;
            }
        }


        public async Task<bool> AddRatingAsync(int productId, int stars, string? comment)
        {
            try
            {
                if (stars < 1 || stars > 5)
                    throw new ArgumentException("Stars must be between 1 and 5");

                var rating = new ProductRating
                {
                    ProductId = productId,
                    Stars = stars,
                    Comment = comment,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<ProductRating>().AddAsync(rating);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding rating for product ID: {ProductId}", productId);
                throw;
            }
        }

    }
}