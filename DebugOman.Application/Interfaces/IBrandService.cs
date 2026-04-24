using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IBrandService
    {
        Task<IEnumerable<Brand>> GetAllAsync();
        Task<IEnumerable<Brand>> GetActiveBrandsAsync();
        Task<IEnumerable<Brand>> GetFeaturedBrandsAsync();
        Task<Brand?> GetByIdAsync(int id);
        Task<Brand?> GetBySlugAsync(string slug);
        Task<Brand> CreateAsync(Brand brand);
        Task UpdateAsync(Brand brand);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(string name);
        Task<bool> ExistsBySlugAsync(string slug);
        Task IncrementViewCountAsync(int id);
        Task ToggleStatusAsync(int id);
        Task UpdateDisplayOrderAsync(int id, int displayOrder);
        Task<BrandStatistics> GetStatisticsAsync();
    }
    public class BrandStatistics
    {
        public int TotalBrands { get; set; }
        public int ActiveBrands { get; set; }
        public int InactiveBrands { get; set; }
        public int FeaturedBrands { get; set; }
        public int TotalProducts { get; set; }
        public int TotalViews { get; set; }
        public int BrandsWithLogos { get; set; }
        public int BrandsWithBanners { get; set; }
    }
}