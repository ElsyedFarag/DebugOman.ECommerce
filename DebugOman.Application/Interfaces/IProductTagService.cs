namespace DebugOman.Application.Interfaces
{
    public interface IProductTagService
    {
        // Get Operations
        Task<IEnumerable<string>> GetByProductIdAsync(int productId);
        Task<IEnumerable<string>> GetPopularTagsAsync(int count = 20);
        Task<Dictionary<string, int>> GetTagStatisticsAsync();

        // Add/Remove Operations
        Task<bool> AddTagAsync(int productId, string tag);
        Task<bool> RemoveTagAsync(int productId, string tag);
        Task<bool> AddTagsBulkAsync(int productId, IEnumerable<string> tags);
        Task<int> RemoveAllTagsAsync(int productId);
    }
}