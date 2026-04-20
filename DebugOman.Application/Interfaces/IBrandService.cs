using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IBrandService
    {
        Task<IEnumerable<Brand>> GetAllAsync();
        Task<Brand?> GetByIdAsync(int id);
        Task<Brand?> GetBySlugAsync(string slug);

        Task<Brand> CreateAsync(Brand brand);
        Task UpdateAsync(Brand brand);
        Task DeleteAsync(int id);

        Task<bool> ExistsAsync(string name);
    }
}