using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace DebugOman.Application.Services
{
    public class ProductCoreService : IProductCoreService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductCoreService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        private static Expression<Func<T, bool>> CombinePredicates<T>(Expression<Func<T, bool>> first, Expression<Func<T, bool>> second)
        {
            var parameter = Expression.Parameter(typeof(T));
            var leftVisitor = new ReplaceExpressionVisitor(first.Parameters[0], parameter);
            var left = leftVisitor.Visit(first.Body);
            var rightVisitor = new ReplaceExpressionVisitor(second.Parameters[0], parameter);
            var right = rightVisitor.Visit(second.Body);
            return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(left, right), parameter);
        }

        private class ReplaceExpressionVisitor : ExpressionVisitor
        {
            private readonly Expression _oldValue;
            private readonly Expression _newValue;
            public ReplaceExpressionVisitor(Expression oldValue, Expression newValue)
            {
                _oldValue = oldValue;
                _newValue = newValue;
            }
            public override Expression Visit(Expression node) => node == _oldValue ? _newValue : base.Visit(node);
        }

        public async Task<IEnumerable<Product>> GetAllAsync()
        {
            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => !p.IsDeleted,
                include: q => q
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .Include(p => p.Images.Where(i => i.IsPrimary))
                    .Include(p => p.Variants),
                asNoTracking: true);
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Product>().FirstOrDefaultAsync(
                predicate: p => p.Id == id && !p.IsDeleted,
                include: q => q
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .Include(p => p.Variants)
                    .Include(p => p.Tags),
                asNoTracking: true);
        }

        public async Task<Product?> GetBySlugAsync(string slug)
        {
            return await _unitOfWork.Repository<Product>().FirstOrDefaultAsync(
                predicate: p => p.Slug == slug && !p.IsDeleted,
                include: q => q
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .Include(p => p.Variants),
                asNoTracking: true);
        }

        public async Task<Product> CreateAsync(Product product)
        {
            if (!await IsSkuUniqueAsync(product.Sku))
                throw new Exception($"Product with SKU '{product.Sku}' already exists");

            product.CreatedAt = DateTime.UtcNow;
            product.UpdatedAt = DateTime.UtcNow;
            product.CreatedBy = "System";
            product.UpdatedBy = "System";
            product.IsDeleted = false;

            await _unitOfWork.Repository<Product>().AddAsync(product);
            await _unitOfWork.SaveChangesAsync();

            return product;
        }

        public async Task UpdateAsync(Product product)
        {
            var existing = await _unitOfWork.Repository<Product>().GetByIdAsync(product.Id);
            if (existing is null) throw new Exception("Product not found");

            if (existing.Sku != product.Sku && !await IsSkuUniqueAsync(product.Sku, product.Id))
                throw new Exception($"Product with SKU '{product.Sku}' already exists");

            existing.Sku = product.Sku;
            existing.Name = product.Name;
            existing.Slug = product.Slug;
            existing.ShortDescription = product.ShortDescription;
            existing.LongDescription = product.LongDescription;
            existing.Price = product.Price;
            existing.CompareAtPrice = product.CompareAtPrice;
            existing.CostPerUnit = product.CostPerUnit;
            existing.DiscountPercentage = product.DiscountPercentage;
            existing.DiscountStartDate = product.DiscountStartDate;
            existing.DiscountEndDate = product.DiscountEndDate;
            existing.Condition = product.Condition;
            existing.IsActive = product.IsActive;
            existing.IsPublished = product.IsPublished;
            existing.IsFeatured = product.IsFeatured;
            existing.IsDigital = product.IsDigital;
            existing.BrandId = product.BrandId;
            existing.CategoryId = product.CategoryId;
            existing.MetaTitle = product.MetaTitle;
            existing.MetaDescription = product.MetaDescription;
            existing.MetaKeywords = product.MetaKeywords;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = "System";

            _unitOfWork.Repository<Product>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
            if (product is null) throw new Exception("Product not found");
            _unitOfWork.Repository<Product>().Delete(product);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
            if (product is null) throw new Exception("Product not found");

            product.IsDeleted = true;
            product.DeletedAt = DateTime.UtcNow;
            product.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllAsync();

            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => (p.Name.Contains(searchTerm) ||
                                 p.Sku.Contains(searchTerm) ||
                                 (p.ShortDescription != null && p.ShortDescription.Contains(searchTerm)) ||
                                 (p.LongDescription != null && p.LongDescription.Contains(searchTerm))) &&
                                p.IsPublished && !p.IsDeleted,
                include: q => q.Include(p => p.Brand).Include(p => p.Category).Include(p => p.Images.Where(i => i.IsPrimary)),
                asNoTracking: true);
        }

        public async Task<Product?> FirstOrDefaultAsync(Expression<Func<Product, bool>> predicate, Func<IQueryable<Product>, IQueryable<Product>>? include = null)
        {
            var finalPredicate = CombinePredicates(p => !p.IsDeleted, predicate);
            return await _unitOfWork.Repository<Product>().FirstOrDefaultAsync(finalPredicate, include, true);
        }

        public async Task<bool> ExistsAsync(Expression<Func<Product, bool>> predicate)
        {
            var finalPredicate = CombinePredicates(p => !p.IsDeleted, predicate);
            return await _unitOfWork.Repository<Product>().ExistsAsync(finalPredicate);
        }

        public async Task<int> CountAsync(Expression<Func<Product, bool>>? predicate = null)
        {
            if (predicate != null)
            {
                var finalPredicate = CombinePredicates(p => !p.IsDeleted, predicate);
                return await _unitOfWork.Repository<Product>().CountAsync(finalPredicate);
            }
            return await _unitOfWork.Repository<Product>().CountAsync(p => !p.IsDeleted);
        }

        public async Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId)
        {
            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => p.CategoryId == categoryId && p.IsPublished && !p.IsDeleted,
                include: q => q.Include(p => p.Brand).Include(p => p.Images.Where(i => i.IsPrimary)),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Product>> GetProductsByBrandAsync(int brandId)
        {
            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => p.BrandId == brandId && p.IsPublished && !p.IsDeleted,
                include: q => q.Include(p => p.Category).Include(p => p.Images.Where(i => i.IsPrimary)),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Product>> GetProductsByPriceRangeAsync(decimal minPrice, decimal maxPrice)
        {
            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => p.Price >= minPrice && p.Price <= maxPrice && p.IsPublished && !p.IsDeleted,
                orderBy: q => q.OrderBy(p => p.Price),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Product>> GetFeaturedProductsAsync(int count = 8)
        {
            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => p.IsFeatured && p.IsPublished && !p.IsDeleted,
                orderBy: q => q.OrderByDescending(p => p.CreatedAt),
                include: q => q.Include(p => p.Brand).Include(p => p.Images.Where(i => i.IsPrimary)),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Product>> GetNewProductsAsync(int count = 8)
        {
            return await _unitOfWork.Repository<Product>().GetAllAsync(
                predicate: p => p.IsPublished && !p.IsDeleted,
                orderBy: q => q.OrderByDescending(p => p.CreatedAt),
                include: q => q.Include(p => p.Brand).Include(p => p.Images.Where(i => i.IsPrimary)),
                asNoTracking: true);
        }

        public async Task<(IEnumerable<Product> Products, int TotalCount)> GetPagedProductsAsync(
            int pageNumber,
            int pageSize,
            Expression<Func<Product, bool>>? predicate = null,
            Func<IQueryable<Product>, IOrderedQueryable<Product>>? orderBy = null,
            Func<IQueryable<Product>, IQueryable<Product>>? include = null)
        {
            var finalPredicate = predicate != null
                ? CombinePredicates(p => !p.IsDeleted, predicate)
                : p => !p.IsDeleted;

            var defaultOrderBy = orderBy ?? (q => q.OrderByDescending(p => p.CreatedAt));
            var defaultInclude = include ?? (q => q
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Include(p => p.Inventories)
                .Include(p => p.Images.Where(i => i.IsPrimary)));

            var (items, totalCount) = await _unitOfWork.Repository<Product>().GetPagedAsync(
                pageNumber,
                pageSize,
                finalPredicate,
                defaultOrderBy,
                defaultInclude,
                true);

            return (items, totalCount);
        }

        public async Task<bool> IsSkuUniqueAsync(string sku, int? excludeId = null)
        {
            if (excludeId.HasValue)
                return !await _unitOfWork.Repository<Product>().ExistsAsync(p => p.Sku == sku && p.Id != excludeId.Value && !p.IsDeleted);
            return !await _unitOfWork.Repository<Product>().ExistsAsync(p => p.Sku == sku && !p.IsDeleted);
        }

        public async Task BulkUpdateStatusAsync(IEnumerable<int> productIds, bool isActive)
        {
            foreach (var id in productIds)
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product is not null)
                {
                    product.IsActive = isActive;
                    product.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Product>().Update(product);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkUpdateFeaturedAsync(IEnumerable<int> productIds, bool isFeatured)
        {
            foreach (var id in productIds)
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product is not null)
                {
                    product.IsFeatured = isFeatured;
                    product.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Product>().Update(product);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkDeleteAsync(IEnumerable<int> productIds)
        {
            foreach (var id in productIds)
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product is not null)
                {
                    product.IsDeleted = true;
                    product.DeletedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Product>().Update(product);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<List<ProductDto>> GetProductsForDropdownAsync()
        {
            return await _unitOfWork.Repository<Product>()
                .Query()
                .Where(p => p.IsActive && !p.IsDeleted)
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    DisplayText = p.Name + " - " + p.Sku,
                    Price = p.Price
                })
                .ToListAsync();
        }

        public class ProductDto
        {
            public int Id { get; set; }
            public string DisplayText { get; set; }
            public decimal Price { get; set; }
        }
    }
}