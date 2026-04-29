using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductCoreService
    {
        // Basic CRUD Operations
        Task<IEnumerable<ProductViewModel>> GetAllAsync();
        Task<ProductViewModel?> GetByIdAsync(int id);
        Task<ProductViewModel?> GetBySlugAsync(string slug);
        Task<Product> CreateAsync(ProductCreateViewModel model);
        Task UpdateAsync(ProductUpdateViewModel model);
        Task DeleteAsync(int id);
        Task SoftDeleteAsync(int id);

        // Search and Filter Operations
        Task<IEnumerable<ProductViewModel>> SearchProductsAsync(string searchTerm);
        Task<IEnumerable<ProductViewModel>> GetProductsByCategoryAsync(int categoryId);
        Task<IEnumerable<ProductViewModel>> GetProductsByBrandAsync(int brandId);
        Task<IEnumerable<ProductViewModel>> GetProductsByPriceRangeAsync(decimal minPrice, decimal maxPrice);
        Task<IEnumerable<ProductViewModel>> GetFeaturedProductsAsync(int count = 8);
        Task<IEnumerable<ProductViewModel>> GetNewProductsAsync(int count = 8);
        Task<IEnumerable<ProductViewModel>> GetAllFilteredAsync(string? searchTerm, int? categoryId, int? brandId);

        // Validation Operations
        Task<bool> IsSkuUniqueAsync(string sku, int? excludeId = null);
        Task<bool> IsSlugUniqueAsync(string slug, int? excludeId = null);
        Task<bool> HasOrdersAsync(int productId);

        // Bulk Operations
        Task BulkUpdateStatusAsync(IEnumerable<int> productIds, bool isActive);
        Task BulkUpdateFeaturedAsync(IEnumerable<int> productIds, bool isFeatured);
        Task BulkUpdateCategoryAsync(IEnumerable<int> productIds, int categoryId);
        Task BulkDeleteAsync(IEnumerable<int> productIds);

        // Pagination
        Task<ProductListViewModel> GetPagedProductsAsync(int pageNumber, int pageSize, string? searchTerm, int? categoryId, int? brandId, string? sortBy, bool sortDescending);
    }
}