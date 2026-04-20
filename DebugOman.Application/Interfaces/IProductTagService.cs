namespace DebugOman.Application.Interfaces
{
    public interface IProductTagService
    {
        Task<IEnumerable<string>> GetByProductIdAsync(int productId);
        Task<bool> AddTagAsync(int productId, string tag);
        Task<bool> RemoveTagAsync(int productId, string tag);
    }
}
