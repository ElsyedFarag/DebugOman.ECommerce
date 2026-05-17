using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace DebugOman.Application.Services
{
    public class ProductCoreService : IProductCoreService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICacheService _cacheService;
        private readonly ILogger<ProductCoreService> _logger;

        public ProductCoreService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICacheService cacheService,
            ILogger<ProductCoreService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _cacheService = cacheService;
            _logger = logger;
        }

        public async Task<IEnumerable<ProductViewModel>> GetAllAsync()
        {
            try
            {
                var cacheKey = "products_all";
                var cachedProducts = await _cacheService.GetAsync<IEnumerable<ProductViewModel>>(cacheKey);

                if (cachedProducts != null)
                    return cachedProducts;

                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => !p.IsDeleted,
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Inventories)
                            .Include(p => p.Category)
                            .Include(p => p.Images.Where(i => i.IsPrimary))
                            .Include(p => p.Variants),
                        asNoTracking: true);

                var result = products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
                await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all products");
                throw;
            }
        }

        public async Task<ProductViewModel?> GetByIdAsync(int id)
        {
            try
            {
                var cacheKey = $"product_{id}";
                var cachedProduct = await _cacheService.GetAsync<ProductViewModel>(cacheKey);

                if (cachedProduct != null)
                    return cachedProduct;

                var product = await _unitOfWork.Repository<Product>()
                    .FirstOrDefaultAsync(
                        predicate: p => p.Id == id && !p.IsDeleted,
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Category)
                            .Include(p => p.Images)
                            .Include(p => p.Variants)
                            .Include(p => p.Tags)
                            .Include(p => p.Inventories),
                        asNoTracking: true);

                if (product == null)
                    return null;

                var viewModel =  new ProductViewModel
                {
                    Id = product.Id,
                    Sku = product.Sku,
                    Name = product.Name,
                    Slug = product.Slug,
                    ShortDescription = product.ShortDescription,
                    LongDescription = product.LongDescription,

                    Price = product.Price,
                    CompareAtPrice = product.CompareAtPrice,
                    CostPerUnit = product.CostPerUnit,

                    DiscountPercentage = product.DiscountPercentage,
                    DiscountStartDate = product.DiscountStartDate,
                    DiscountEndDate = product.DiscountEndDate,

                    Condition = product.Condition,

                    IsActive = product.IsActive,
                    IsPublished = product.IsPublished,
                    IsFeatured = product.IsFeatured,
                    IsDigital = product.IsDigital,
                    AllowPreOrder = product.AllowPreOrder,
                    AllowBackOrder = product.AllowBackOrder,

                    BrandId = product.BrandId,
                    BrandName = product.Brand != null ? product.Brand.Name : null,

                    CategoryId = product.CategoryId,
                    CategoryName = product.Category != null ? product.Category.Name : null,

                    MetaTitle = product.MetaTitle,
                    MetaDescription = product.MetaDescription,
                    MetaKeywords = product.MetaKeywords,

                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt,
                    CreatedBy = product.CreatedBy,
                    UpdatedBy = product.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = product.HasActiveDiscount(),

                    DiscountedPrice = product.GetDiscountedPrice(),

                    StockQuantity = product.GetTotalAvailableStock(),

                    StockStatus = product.GetStockStatus().ToString(),

                    AverageRating = product.GetAverageRating(),

                    RatingsCount = product.GetRatingsCount(),

                    PrimaryImageUrl = product.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = product.GetPrimaryThumbnailUrl()

                };

                var inventory = await _unitOfWork.Repository<Inventory>()
                    .FirstOrDefaultAsync(i => i.ProductId == id);

                if (inventory != null)
                {
                    viewModel.StockQuantity = inventory.AvailableQuantity;
                    inventory.UpdateStockStatus();
                    viewModel.StockStatus = inventory.StockStatus.ToString();
                }

                var ratings = await _unitOfWork.Repository<ProductRating>()
                    .GetAllAsync(r => r.ProductId == id, asNoTracking: true);

                if (ratings.Any())
                {
                    viewModel.AverageRating = ratings.Average(r => r.Stars);
                    viewModel.RatingsCount = ratings.Count();
                }

                await _cacheService.SetAsync(cacheKey, viewModel, TimeSpan.FromMinutes(15));

                return viewModel;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product by ID: {ProductId}", id);
                throw;
            }
        }

        public async Task<ProductViewModel?> GetBySlugAsync(string slug)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>()
                    .FirstOrDefaultAsync(
                        predicate: p => p.Slug == slug && !p.IsDeleted,
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Category)
                            .Include(p => p.Images)
                            .Include(p => p.Variants),
                        asNoTracking: true);

                var viewModel = new ProductViewModel
                {
                    Id = product.Id,
                    Sku = product.Sku,
                    Name = product.Name,
                    Slug = product.Slug,
                    ShortDescription = product.ShortDescription,
                    LongDescription = product.LongDescription,

                    Price = product.Price,
                    CompareAtPrice = product.CompareAtPrice,
                    CostPerUnit = product.CostPerUnit,

                    DiscountPercentage = product.DiscountPercentage,
                    DiscountStartDate = product.DiscountStartDate,
                    DiscountEndDate = product.DiscountEndDate,

                    Condition = product.Condition,

                    IsActive = product.IsActive,
                    IsPublished = product.IsPublished,
                    IsFeatured = product.IsFeatured,
                    IsDigital = product.IsDigital,
                    AllowPreOrder = product.AllowPreOrder,
                    AllowBackOrder = product.AllowBackOrder,

                    BrandId = product.BrandId,
                    BrandName = product.Brand != null ? product.Brand.Name : null,

                    CategoryId = product.CategoryId,
                    CategoryName = product.Category != null ? product.Category.Name : null,

                    MetaTitle = product.MetaTitle,
                    MetaDescription = product.MetaDescription,
                    MetaKeywords = product.MetaKeywords,

                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt,
                    CreatedBy = product.CreatedBy,
                    UpdatedBy = product.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = product.HasActiveDiscount(),

                    DiscountedPrice = product.GetDiscountedPrice(),

                    StockQuantity = product.GetTotalAvailableStock(),

                    StockStatus = product.GetStockStatus().ToString(),

                    AverageRating = product.GetAverageRating(),

                    RatingsCount = product.GetRatingsCount(),

                    PrimaryImageUrl = product.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = product.GetPrimaryThumbnailUrl()

                };


                return product == null ? null : viewModel;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product by slug: {Slug}", slug);
                throw;
            }
        }

        public async Task<Product> CreateAsync(ProductCreateViewModel model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.Sku))
                    throw new ArgumentException("SKU is required");

                if (!await IsSkuUniqueAsync(model.Sku))
                    throw new InvalidOperationException($"Product with SKU '{model.Sku}' already exists.");

                var slug = string.IsNullOrEmpty(model.Slug) ? GenerateSlug(model.Name) : model.Slug!;

                if (!await IsSlugUniqueAsync(slug))
                    slug = GenerateSlug($"{slug}-{DateTime.Now.Ticks}");

                var product = _mapper.Map<Product>(model);
                product.Slug = slug;
                product.Sku = model.Sku.Trim().ToUpper();
                product.Name = model.Name.Trim();

                ValidateProduct(product);

                await _unitOfWork.Repository<Product>().AddAsync(product);
                await _unitOfWork.SaveChangesAsync();

                await ClearProductCache();

                return product;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                throw;
            }
        }

        public async Task UpdateAsync(ProductUpdateViewModel model)
        {
            try
            {
                var existing = await _unitOfWork.Repository<Product>().GetByIdAsync(model.Id);
                if (existing == null)
                    throw new InvalidOperationException("Product not found");

                if (existing.Sku != model.Sku && !await IsSkuUniqueAsync(model.Sku, model.Id))
                    throw new InvalidOperationException($"Product with SKU '{model.Sku}' already exists");

                _mapper.Map(model, existing);
                ValidateProduct(existing);

                _unitOfWork.Repository<Product>().Update(existing);
                await _unitOfWork.SaveChangesAsync();

                await _cacheService.RemoveAsync($"product_{model.Id}");
                await ClearProductCache();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product ID: {ProductId}", model.Id);
                throw;
            }
        }

        public async Task DeleteAsync(int id)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product == null)
                    throw new InvalidOperationException("Product not found");

                _unitOfWork.Repository<Product>().Delete(product);
                await _unitOfWork.SaveChangesAsync();

                await _cacheService.RemoveAsync($"product_{id}");
                await ClearProductCache();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product ID: {ProductId}", id);
                throw;
            }
        }

        public async Task SoftDeleteAsync(int id)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product == null)
                    throw new InvalidOperationException("Product not found");

                product.IsDeleted = true;
                product.DeletedAt = DateTime.UtcNow;
                product.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Product>().Update(product);
                await _unitOfWork.SaveChangesAsync();

                await _cacheService.RemoveAsync($"product_{id}");
                await ClearProductCache();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting product ID: {ProductId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> SearchProductsAsync(string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                    return await GetAllAsync();

                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => (p.Name.Contains(searchTerm) ||
                                         p.Sku.Contains(searchTerm) ||
                                         (p.ShortDescription != null && p.ShortDescription.Contains(searchTerm)) ||
                                         (p.LongDescription != null && p.LongDescription.Contains(searchTerm))) &&
                                        p.IsPublished && !p.IsDeleted,
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Category)
                            .Include(p => p.Images.Where(i => i.IsPrimary))
                            .Include(p => p.Inventories),
                        asNoTracking: true);

                return products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching products with term: {SearchTerm}", searchTerm);
                throw;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> GetProductsByCategoryAsync(int categoryId)
        {
            try
            {
                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => p.CategoryId == categoryId && p.IsPublished && !p.IsDeleted,
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Images.Where(i => i.IsPrimary)),
                        asNoTracking: true);

                return products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting products by category ID: {CategoryId}", categoryId);
                throw;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> GetProductsByBrandAsync(int brandId)
        {
            try
            {
                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => p.BrandId == brandId && p.IsPublished && !p.IsDeleted,
                        include: q => q
                            .Include(p => p.Category)
                            .Include(p => p.Images.Where(i => i.IsPrimary)),
                        asNoTracking: true);

                return products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting products by brand ID: {BrandId}", brandId);
                throw;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> GetProductsByPriceRangeAsync(decimal minPrice, decimal maxPrice)
        {
            try
            {
                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => p.Price >= minPrice && p.Price <= maxPrice && p.IsPublished && !p.IsDeleted,
                        orderBy: q => q.OrderBy(p => p.Price),
                        asNoTracking: true);

                return products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting products by price range: {MinPrice} - {MaxPrice}", minPrice, maxPrice);
                throw;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> GetFeaturedProductsAsync(int count = 8)
        {
            try
            {
                var cacheKey = $"featured_products_{count}";
                var cached = await _cacheService.GetAsync<IEnumerable<ProductViewModel>>(cacheKey);

                if (cached != null)
                    return cached;

                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => p.IsFeatured && p.IsPublished && !p.IsDeleted,
                        orderBy: q => q.OrderByDescending(p => p.CreatedAt),
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Images.Where(i => i.IsPrimary)),
                        asNoTracking: true,
                        take: count);

                var result = products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
                await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromMinutes(30));

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting featured products");
                throw;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> GetNewProductsAsync(int count = 8)
        {
            try
            {
                var products = await _unitOfWork.Repository<Product>()
                    .GetAllAsync(
                        predicate: p => p.IsPublished && !p.IsDeleted,
                        orderBy: q => q.OrderByDescending(p => p.CreatedAt),
                        include: q => q
                            .Include(p => p.Brand)
                            .Include(p => p.Images.Where(i => i.IsPrimary)),
                        asNoTracking: true,
                        take: count);

                return products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting new products");
                throw;
            }
        }

        public async Task<bool> IsSkuUniqueAsync(string sku, int? excludeId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sku))
                    return false;

                var normalizedSku = sku.ToUpper();

                if (excludeId.HasValue)
                    return !await _unitOfWork.Repository<Product>()
                        .ExistsAsync(p => p.Sku == normalizedSku && p.Id != excludeId.Value && !p.IsDeleted);

                return !await _unitOfWork.Repository<Product>()
                    .ExistsAsync(p => p.Sku == normalizedSku && !p.IsDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking SKU uniqueness: {Sku}", sku);
                throw;
            }
        }

        public async Task<bool> IsSlugUniqueAsync(string slug, int? excludeId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(slug))
                    return false;

                if (excludeId.HasValue)
                    return !await _unitOfWork.Repository<Product>()
                        .ExistsAsync(p => p.Slug == slug && p.Id != excludeId.Value && !p.IsDeleted);

                return !await _unitOfWork.Repository<Product>()
                    .ExistsAsync(p => p.Slug == slug && !p.IsDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking slug uniqueness: {Slug}", slug);
                throw;
            }
        }

        public async Task BulkUpdateStatusAsync(IEnumerable<int> productIds, bool isActive)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var id in productIds)
                {
                    var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                    if (product != null)
                    {
                        product.IsActive = isActive;
                        product.UpdatedAt = DateTime.UtcNow;
                        _unitOfWork.Repository<Product>().Update(product);
                        await _cacheService.RemoveAsync($"product_{id}");
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                await ClearProductCache();
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error in bulk status update");
                throw;
            }
        }

        public async Task BulkUpdateFeaturedAsync(IEnumerable<int> productIds, bool isFeatured)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var id in productIds)
                {
                    var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                    if (product != null)
                    {
                        product.IsFeatured = isFeatured;
                        product.UpdatedAt = DateTime.UtcNow;
                        _unitOfWork.Repository<Product>().Update(product);
                        await _cacheService.RemoveAsync($"product_{id}");
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                await ClearProductCache();
                await _cacheService.RemoveByPatternAsync("featured_products_*");
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error in bulk featured update");
                throw;
            }
        }

        public async Task BulkUpdateCategoryAsync(IEnumerable<int> productIds, int categoryId)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var id in productIds)
                {
                    var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                    if (product != null)
                    {
                        product.CategoryId = categoryId;
                        product.UpdatedAt = DateTime.UtcNow;
                        _unitOfWork.Repository<Product>().Update(product);
                        await _cacheService.RemoveAsync($"product_{id}");
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                await ClearProductCache();
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error in bulk category update");
                throw;
            }
        }

        public async Task BulkDeleteAsync(IEnumerable<int> productIds)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var id in productIds)
                {
                    var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                    if (product != null)
                    {
                        product.IsDeleted = true;
                        product.DeletedAt = DateTime.UtcNow;
                        _unitOfWork.Repository<Product>().Update(product);
                        await _cacheService.RemoveAsync($"product_{id}");
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                await ClearProductCache();
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error in bulk delete");
                throw;
            }
        }

        public async Task<ProductListViewModel> GetPagedProductsAsync(
            int pageNumber,
            int pageSize,
            string? searchTerm,
            int? categoryId,
            int? brandId,
            string? sortBy,
            bool sortDescending)
        {
            try
            {
                var query = _unitOfWork.Repository<Product>()
                    .Query()
                    .Where(p => !p.IsDeleted);

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(p => p.Name.Contains(searchTerm) ||
                                             p.Sku.Contains(searchTerm) ||
                                             (p.ShortDescription != null && p.ShortDescription.Contains(searchTerm)));
                }

                if (categoryId.HasValue && categoryId.Value > 0)
                    query = query.Where(p => p.CategoryId == categoryId);

                if (brandId.HasValue && brandId.Value > 0)
                    query = query.Where(p => p.BrandId == brandId);

                query = (sortBy?.ToLower()) switch
                {
                    "name" => sortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
                    "price" => sortDescending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
                    "createdat" => sortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
                    "sku" => sortDescending ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku),
                    _ => query.OrderByDescending(p => p.CreatedAt)
                };

                var totalCount = await query.CountAsync();

                var products = await query
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .Include(p => p.Inventories)
                    .Include(p => p.Images.Where(i => i.IsPrimary))
                    .AsNoTracking()
                    .ToListAsync();


                return new ProductListViewModel
                {
                    Products = products.Select(p => new ProductViewModel
                    {
                        Id = p.Id,
                        Sku = p.Sku,
                        Name = p.Name,
                        Slug = p.Slug,
                        ShortDescription = p.ShortDescription,
                        LongDescription = p.LongDescription,

                        Price = p.Price,
                        CompareAtPrice = p.CompareAtPrice,
                        CostPerUnit = p.CostPerUnit,

                        DiscountPercentage = p.DiscountPercentage,
                        DiscountStartDate = p.DiscountStartDate,
                        DiscountEndDate = p.DiscountEndDate,

                        Condition = p.Condition,

                        IsActive = p.IsActive,
                        IsPublished = p.IsPublished,
                        IsFeatured = p.IsFeatured,
                        IsDigital = p.IsDigital,
                        AllowPreOrder = p.AllowPreOrder,
                        AllowBackOrder = p.AllowBackOrder,

                        BrandId = p.BrandId,
                        BrandName = p.Brand != null ? p.Brand.Name : null,

                        CategoryId = p.CategoryId,
                        CategoryName = p.Category != null ? p.Category.Name : null,

                        MetaTitle = p.MetaTitle,
                        MetaDescription = p.MetaDescription,
                        MetaKeywords = p.MetaKeywords,

                        CreatedAt = p.CreatedAt,
                        UpdatedAt = p.UpdatedAt,
                        CreatedBy = p.CreatedBy,
                        UpdatedBy = p.UpdatedBy,

                        // Calculated Properties
                        HasActiveDiscount = p.HasActiveDiscount(),

                        DiscountedPrice = p.GetDiscountedPrice(),

                        StockQuantity = p.GetTotalAvailableStock(),

                        StockStatus = p.GetStockStatus().ToString(),

                        AverageRating = p.GetAverageRating(),

                        RatingsCount = p.GetRatingsCount(),

                        PrimaryImageUrl = p.GetPrimaryImageUrl(),

                        PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                    }).ToList(),

                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    SearchTerm = searchTerm,
                    CategoryId = categoryId,
                    BrandId = brandId,
                    SortBy = sortBy,
                    SortDescending = sortDescending
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged products");
                throw;
            }
        }

        public async Task<bool> HasOrdersAsync(int productId)
        {
            try
            {
                return await _unitOfWork.Repository<OrderLine>()
                    .ExistsAsync(oi => oi.ProductId == productId);
            }
            catch
            {
                return false;
            }
        }

        public async Task<IEnumerable<ProductViewModel>> GetAllFilteredAsync(string? searchTerm, int? categoryId, int? brandId)
        {
            try
            {
                var query = _unitOfWork.Repository<Product>()
                    .Query()
                    .Where(p => !p.IsDeleted);

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(p => p.Name.Contains(searchTerm) || p.Sku.Contains(searchTerm));
                }

                if (categoryId.HasValue)
                    query = query.Where(p => p.CategoryId == categoryId);

                if (brandId.HasValue)
                    query = query.Where(p => p.BrandId == brandId);

                var products = await query
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .Include(p => p.Images.Where(i => i.IsPrimary))
                    .AsNoTracking()
                    .ToListAsync();

                return products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Slug = p.Slug,
                    ShortDescription = p.ShortDescription,
                    LongDescription = p.LongDescription,

                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    CostPerUnit = p.CostPerUnit,

                    DiscountPercentage = p.DiscountPercentage,
                    DiscountStartDate = p.DiscountStartDate,
                    DiscountEndDate = p.DiscountEndDate,

                    Condition = p.Condition,

                    IsActive = p.IsActive,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    IsDigital = p.IsDigital,
                    AllowPreOrder = p.AllowPreOrder,
                    AllowBackOrder = p.AllowBackOrder,

                    BrandId = p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,

                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    MetaKeywords = p.MetaKeywords,

                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,

                    // Calculated Properties
                    HasActiveDiscount = p.HasActiveDiscount(),

                    DiscountedPrice = p.GetDiscountedPrice(),

                    StockQuantity = p.GetTotalAvailableStock(),

                    StockStatus = p.GetStockStatus().ToString(),

                    AverageRating = p.GetAverageRating(),

                    RatingsCount = p.GetRatingsCount(),

                    PrimaryImageUrl = p.GetPrimaryImageUrl(),

                    PrimaryThumbnailUrl = p.GetPrimaryThumbnailUrl()

                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting filtered products");
                throw;
            }
        }

        private void ValidateProduct(Product product)
        {
            if (product.DiscountPercentage > 0)
            {
                if (!product.DiscountStartDate.HasValue || !product.DiscountEndDate.HasValue)
                    throw new ValidationException("Start and end dates are required when discount percentage is set");

                if (product.DiscountStartDate > product.DiscountEndDate)
                    throw new ValidationException("Discount start date cannot be after end date");
            }
        }

        private string GenerateSlug(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            var slug = name.ToLowerInvariant();
            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = Regex.Replace(slug, @"\s+", "-");
            slug = Regex.Replace(slug, @"-+", "-");
            slug = slug.Trim('-');

            return slug;
        }

        private async Task ClearProductCache()
        {
            await _cacheService.RemoveAsync("products_all");
            await _cacheService.RemoveByPatternAsync("featured_products_*");
            await _cacheService.RemoveByPatternAsync("product_*");
        }
    }
}