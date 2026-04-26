using DebugOman.Application.ViewModels.Brands;

namespace DebugOman.Application.Interfaces
{
    public interface IBrandService
    {
        // LIST
        Task<BrandsManagementViewModel> GetAllAsync();
        Task<BrandsManagementViewModel> GetAllAsync(string searchTerm, string statusFilter, string featuredFilter);
        Task<IEnumerable<BrandSelectListViewModel>> GetBrandsSelectList();
        Task<IEnumerable<BrandListItemViewModel>> GetActiveBrandsAsync();
        Task<IEnumerable<BrandListItemViewModel>> GetFeaturedBrandsAsync();

        // DETAILS
        Task<BrandDetailsViewModel?> GetByIdAsync(int id);
        Task<BrandDetailsViewModel?> GetBySlugAsync(string slug);

        // CREATE
        Task<int> CreateAsync(CreateBrandViewModel model);

        // UPDATE
        Task UpdateAsync(EditBrandViewModel model);

        // DELETE
        Task DeleteAsync(int id);

        // VALIDATION
        Task<bool> ExistsAsync(string name);
        Task<bool> ExistsBySlugAsync(string slug);

        // ACTIONS
        Task IncrementViewCountAsync(int id);
        Task ToggleStatusAsync(int id);
        Task UpdateDisplayOrderAsync(int id, int displayOrder);
    }
}