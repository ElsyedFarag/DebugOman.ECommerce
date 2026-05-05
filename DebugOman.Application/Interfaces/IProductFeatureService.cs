using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductFeatureService
    {
        // ========================
        // Feature Management
        // ========================
        Task<IEnumerable<ProductFeatureViewModel>> GetAllFeaturesAsync();
        Task<ProductFeatureViewModel?> GetFeatureByIdAsync(int id);

        Task<ProductFeature> CreateFeatureAsync(CreateProductFeatureViewModel model);
        Task UpdateFeatureAsync(ProductFeature feature);
        Task DeleteFeatureAsync(int id);

        // ========================
        // Product ارتباط بالـ Feature
        // ========================
        Task<IEnumerable<ProductFeatureViewModel>> GetProductFeaturesAsync(int productId);

        Task<bool> AssignFeatureToProductAsync(AssignFeatureToProductViewModel model);

        Task<bool> RemoveFeatureFromProductAsync(int productId, int featureId);

        Task<bool> UpdateFeatureValueAsync(int productId, int featureId, string value);
    }
}
