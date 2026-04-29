using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class ProductPricingService : IProductPricingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ProductPricingService> _logger;

        public ProductPricingService(
            IUnitOfWork unitOfWork,
            ILogger<ProductPricingService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<bool> ApplyDiscountAsync(int productId, decimal discountPercentage, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                if (discountPercentage < 0 || discountPercentage > 100)
                    throw new ArgumentException("Discount percentage must be between 0 and 100");

                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
                if (product == null) return false;

                startDate ??= DateTime.UtcNow;

                if (startDate > endDate)
                    throw new ArgumentException("Start date cannot be after end date");

                var discountedPrice = product.Price - (product.Price * discountPercentage / 100);

                var priceHistory = new ProductPriceHistory
                {
                    ProductId = productId,
                    OldPrice = product.Price,
                    NewPrice = discountedPrice,
                    ChangedAt = DateTime.UtcNow,
                    ChangeReason = $"Applied discount of {discountPercentage}%"
                };
                await _unitOfWork.Repository<ProductPriceHistory>().AddAsync(priceHistory);

                product.DiscountPercentage = discountPercentage;
                product.DiscountStartDate = startDate;
                product.DiscountEndDate = endDate;
                product.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Product>().Update(product);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying discount for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> RemoveDiscountAsync(int productId)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
                if (product == null) return false;

                // Add price history for removal
                var priceHistory = new ProductPriceHistory
                {
                    ProductId = productId,
                    OldPrice = product.GetDiscountedPrice(),
                    NewPrice = product.Price,
                    ChangedAt = DateTime.UtcNow,
                    ChangeReason = "Removed discount"
                };
                await _unitOfWork.Repository<ProductPriceHistory>().AddAsync(priceHistory);

                product.DiscountPercentage = 0;
                product.DiscountStartDate = null;
                product.DiscountEndDate = null;
                product.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Product>().Update(product);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing discount for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<decimal> GetDiscountedPriceAsync(int productId)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
                return product?.GetDiscountedPrice() ?? 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting discounted price for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<ProductPriceHistory>> GetPriceHistoryAsync(int productId)
        {
            try
            {
                return await _unitOfWork.Repository<ProductPriceHistory>()
                    .GetAllAsync(
                        h => h.ProductId == productId,
                        q => q.OrderByDescending(h => h.ChangedAt),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting price history for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> UpdatePriceAsync(int productId, decimal newPrice, string? reason = null)
        {
            try
            {
                if (newPrice < 0)
                    throw new ArgumentException("Price cannot be negative");

                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
                if (product == null) return false;

                var priceHistory = new ProductPriceHistory
                {
                    ProductId = productId,
                    OldPrice = product.Price,
                    NewPrice = newPrice,
                    ChangedAt = DateTime.UtcNow,
                    ChangeReason = reason ?? "Manual price update"
                };
                await _unitOfWork.Repository<ProductPriceHistory>().AddAsync(priceHistory);

                product.Price = newPrice;
                product.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Product>().Update(product);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating price for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ApplyBulkDiscountAsync(IEnumerable<int> productIds, decimal discountPercentage, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var productId in productIds)
                {
                    await ApplyDiscountAsync(productId, discountPercentage, startDate, endDate);
                }

                await _unitOfWork.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error applying bulk discount");
                throw;
            }
        }

        public async Task<bool> UpdateBulkPricesAsync(Dictionary<int, decimal> priceUpdates, string? reason = null)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var update in priceUpdates)
                {
                    await UpdatePriceAsync(update.Key, update.Value, reason);
                }

                await _unitOfWork.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error updating bulk prices");
                throw;
            }
        }
    }
}