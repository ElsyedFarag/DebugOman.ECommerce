using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Services
{
    public class ProductRatingService : IProductRatingService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductRatingService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<double> GetAverageRatingAsync(int productId)
        {
            var ratings = await _unitOfWork.Repository<ProductRating>().GetAllAsync(r => r.ProductId == productId, asNoTracking: true);
            return !ratings.Any() ? 0 : ratings.Average(r => r.Stars);
        }

        public async Task<bool> AddRatingAsync(int productId, int stars, string? comment)
        {
            var rating = new ProductRating { ProductId = productId, Stars = stars, Comment = comment, CreatedAt = DateTime.UtcNow };
            await _unitOfWork.Repository<ProductRating>().AddAsync(rating);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<ProductRating>> GetProductRatingsAsync(int productId)
            => await _unitOfWork.Repository<ProductRating>().GetAllAsync(r => r.ProductId == productId, q => q.OrderByDescending(r => r.CreatedAt), asNoTracking: true);
    }
}
