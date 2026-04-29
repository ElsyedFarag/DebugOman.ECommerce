namespace DebugOman.Application.Interfaces
{
    public interface ICacheService
    {
        // Basic Cache Operations
        Task<T?> GetAsync<T>(string key);
        Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
        Task RemoveAsync(string key);
        Task<bool> ExistsAsync(string key);

        // Advanced Operations
        Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);
        Task RemoveByPatternAsync(string pattern);
        Task ClearAllAsync();

        // Cache Keys
        string GetProductCacheKey(int productId);
        string GetProductsListCacheKey(int page, int pageSize, string? searchTerm);
        string GetCategoryCacheKey(int categoryId);
        string GetBrandCacheKey(int brandId);
    }
}