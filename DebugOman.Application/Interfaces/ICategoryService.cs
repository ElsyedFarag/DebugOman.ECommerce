using DebugOman.Application.ViewModels.Categories;

namespace DebugOman.Application.Interfaces
{
    public interface ICategoryService
    {
        Task<CategoriesManagementViewModel> GetAllAsync();
        Task<IEnumerable<CategorySelectListViewModel>> GetCategoriesSelectList();

        Task<CategoryDetailsViewModel?> GetByIdAsync(int id);
        Task<CategoryDetailsViewModel?> GetBySlugAsync(string slug);

        Task<CategoryDetailsViewModel> CreateAsync(CreateCategoryViewModel model, string userId, string userName);
        Task UpdateAsync(EditCategoryViewModel model, string userId, string userName);
        Task DeleteAsync(int id, string userId, string userName);

        Task<bool> ExistsAsync(string name);
    }

}