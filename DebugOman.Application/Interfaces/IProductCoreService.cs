using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq.Expressions;
using static DebugOman.Application.Services.ProductCoreService;

namespace DebugOman.Application.Interfaces
{
    public interface IProductCoreService
    {
        // CRUD الأساسية
        Task<IEnumerable<Product>> GetAllAsync();
        Task<List<ProductDto>> GetProductsForDropdownAsync();

        Task<Product?> GetByIdAsync(int id);
        Task<Product?> GetBySlugAsync(string slug);
        Task<Product> CreateAsync(Product product);
        Task UpdateAsync(Product product);
        Task DeleteAsync(int id);
        Task SoftDeleteAsync(int id);

        // البحث
        Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm);
        Task<Product?> FirstOrDefaultAsync(Expression<Func<Product, bool>> predicate, Func<IQueryable<Product>, IQueryable<Product>>? include = null);
        Task<bool> ExistsAsync(Expression<Func<Product, bool>> predicate);
        Task<int> CountAsync(Expression<Func<Product, bool>>? predicate = null);

        // التصفية حسب الشروط
        Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId);
        Task<IEnumerable<Product>> GetProductsByBrandAsync(int brandId);
        Task<IEnumerable<Product>> GetProductsByPriceRangeAsync(decimal minPrice, decimal maxPrice);
        Task<IEnumerable<Product>> GetFeaturedProductsAsync(int count = 8);
        Task<IEnumerable<Product>> GetNewProductsAsync(int count = 8);

        // Pagination
        Task<(IEnumerable<Product> Products, int TotalCount)> GetPagedProductsAsync(
            int pageNumber,
            int pageSize,
            Expression<Func<Product, bool>>? predicate = null,
            Func<IQueryable<Product>, IOrderedQueryable<Product>>? orderBy = null,
            Func<IQueryable<Product>, IQueryable<Product>>? include = null);

        // التحقق
        Task<bool> IsSkuUniqueAsync(string sku, int? excludeId = null);

        // العمليات الجماعية
        Task BulkUpdateStatusAsync(IEnumerable<int> productIds, bool isActive);
        Task BulkUpdateFeaturedAsync(IEnumerable<int> productIds, bool isFeatured);
        Task BulkDeleteAsync(IEnumerable<int> productIds);
    }
}