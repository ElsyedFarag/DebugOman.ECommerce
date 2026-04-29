using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class ProductTagService : IProductTagService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ProductTagService> _logger;

        public ProductTagService(
            IUnitOfWork unitOfWork,
            ILogger<ProductTagService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<IEnumerable<string>> GetByProductIdAsync(int productId)
        {
            try
            {
                var tags = await _unitOfWork.Repository<ProductTag>()
                    .GetAllAsync(t => t.ProductId == productId, asNoTracking: true);
                return tags.Select(t => t.Tag);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tags for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> AddTagAsync(int productId, string tag)
        {
            try
            {
                var normalizedTag = tag.ToLower().Trim();

                // Check if tag already exists
                var exists = await _unitOfWork.Repository<ProductTag>()
                    .ExistsAsync(t => t.ProductId == productId && t.Tag == normalizedTag);

                if (exists)
                    return false;

                var productTag = new ProductTag
                {
                    ProductId = productId,
                    Tag = normalizedTag
                };

                await _unitOfWork.Repository<ProductTag>().AddAsync(productTag);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding tag for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> RemoveTagAsync(int productId, string tag)
        {
            try
            {
                var normalizedTag = tag.ToLower().Trim();
                var productTag = await _unitOfWork.Repository<ProductTag>()
                    .FirstOrDefaultAsync(t => t.ProductId == productId && t.Tag == normalizedTag);

                if (productTag == null) return false;

                _unitOfWork.Repository<ProductTag>().Delete(productTag);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing tag for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> AddTagsBulkAsync(int productId, IEnumerable<string> tags)
        {
            try
            {
                var existingTags = await GetByProductIdAsync(productId);
                var existingTagsSet = new HashSet<string>(existingTags);

                var newTags = tags
                    .Select(t => t.ToLower().Trim())
                    .Where(t => !string.IsNullOrWhiteSpace(t) && !existingTagsSet.Contains(t))
                    .Select(t => new ProductTag { ProductId = productId, Tag = t })
                    .ToList();

                if (!newTags.Any())
                    return false;

                foreach (var tag in newTags)
                {
                    await _unitOfWork.Repository<ProductTag>().AddAsync(tag);
                }

                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding bulk tags for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<int> RemoveAllTagsAsync(int productId)
        {
            try
            {
                var tags = await _unitOfWork.Repository<ProductTag>()
                    .GetAllAsync(t => t.ProductId == productId);

                var count = tags.Count();

                foreach (var tag in tags)
                {
                    _unitOfWork.Repository<ProductTag>().Delete(tag);
                }

                await _unitOfWork.SaveChangesAsync();
                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing all tags for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<string>> GetPopularTagsAsync(int count = 20)
        {
            try
            {
                var popularTags = await _unitOfWork.Repository<ProductTag>()
                    .Query()
                    .GroupBy(t => t.Tag)
                    .Select(g => new { Tag = g.Key, Count = g.Count() })
                    .OrderByDescending(g => g.Count)
                    .Take(count)
                    .Select(g => g.Tag)
                    .ToListAsync();

                return popularTags;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting popular tags");
                throw;
            }
        }

        public async Task<Dictionary<string, int>> GetTagStatisticsAsync()
        {
            try
            {
                var statistics = await _unitOfWork.Repository<ProductTag>()
                    .Query()
                    .GroupBy(t => t.Tag)
                    .Select(g => new { Tag = g.Key, Count = g.Count() })
                    .OrderByDescending(g => g.Count)
                    .ToDictionaryAsync(g => g.Tag, g => g.Count);

                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tag statistics");
                throw;
            }
        }
    }
}