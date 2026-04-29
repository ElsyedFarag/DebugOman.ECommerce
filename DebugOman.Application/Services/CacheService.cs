using DebugOman.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DebugOman.Application.Services
{
    public class CacheService : ICacheService
    {
        private readonly IDistributedCache _cache;
        private readonly ILogger<CacheService> _logger;

        public CacheService(IDistributedCache cache, ILogger<CacheService> logger)
        {
            _cache = cache;
            _logger = logger;
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                var data = await _cache.GetStringAsync(key);
                if (string.IsNullOrEmpty(data))
                    return default;

                return JsonSerializer.Deserialize<T>(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cache for key: {Key}", key);
                return default;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            try
            {
                var options = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(30),
                    SlidingExpiration = TimeSpan.FromMinutes(10)
                };

                var data = JsonSerializer.Serialize(value);
                await _cache.SetStringAsync(key, data, options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting cache for key: {Key}", key);
            }
        }

        public async Task RemoveAsync(string key)
        {
            try
            {
                await _cache.RemoveAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing cache for key: {Key}", key);
            }
        }

        public async Task<bool> ExistsAsync(string key)
        {
            try
            {
                var data = await _cache.GetStringAsync(key);
                return !string.IsNullOrEmpty(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking cache existence for key: {Key}", key);
                return false;
            }
        }

        public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
        {
            var cached = await GetAsync<T>(key);
            if (cached != null)
                return cached;

            var value = await factory();
            await SetAsync(key, value, expiration);
            return value;
        }

        public async Task RemoveByPatternAsync(string pattern)
        {
            // Note: This is a simplified version. For production, use Redis KEYS or SCAN
            // or implement a separate service for pattern-based cache invalidation
            try
            {
                // This is a limitation of IDistributedCache
                // Consider using Redis directly for pattern-based deletion
                _logger.LogWarning("Pattern-based cache deletion not fully supported with IDistributedCache. Pattern: {Pattern}", pattern);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing cache by pattern: {Pattern}", pattern);
            }
        }

        public async Task ClearAllAsync()
        {
            // This is generally not recommended and not fully supported by IDistributedCache
            // Use specific cache keys for invalidation instead
            _logger.LogWarning("Clear all cache operation not supported. Use specific key removal instead.");
            await Task.CompletedTask;
        }

        public string GetProductCacheKey(int productId)
        {
            return $"product_{productId}";
        }

        public string GetProductsListCacheKey(int page, int pageSize, string? searchTerm)
        {
            return $"products_list_{page}_{pageSize}_{searchTerm ?? "all"}";
        }

        public string GetCategoryCacheKey(int categoryId)
        {
            return $"category_{categoryId}";
        }

        public string GetBrandCacheKey(int brandId)
        {
            throw new NotImplementedException();
        }
    }
}