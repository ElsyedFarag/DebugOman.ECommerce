using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IQueryable<Product> _products;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ProductsController> _logger;
        public ProductsController(IUnitOfWork unitOfWork, IMemoryCache cache, ILogger<ProductsController> logger)
        {
            _unitOfWork = unitOfWork;
            _products = _unitOfWork.Repository<Product>().Query().AsNoTracking();
            _cache = cache;
            _logger = logger;
        }

        // GET: api/products
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? categoryId,
            [FromQuery] int? brandId,
            [FromQuery] string? search,
            [FromQuery] string? sort = "newest",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] bool? isFeatured = null,
            [FromQuery] bool? isOnSale = null,
            [FromQuery] bool? inStock = null)
        {
            try
            {
                var query = _products
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Images)
                    .Include(p => p.Ratings)
                    .Include(p => p.Inventories)
                    .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted);

                if (categoryId.HasValue)
                {
                    query = query.Where(p => p.CategoryId == categoryId.Value);
                }

                if (brandId.HasValue)
                {
                    query = query.Where(p => p.BrandId == brandId.Value);
                }

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(p =>
                        p.Name.Contains(search) ||
                        (p.ShortDescription != null && p.ShortDescription.Contains(search)) ||
                        p.Sku.Contains(search));
                }

                if (minPrice.HasValue)
                {
                    query = query.Where(p => p.Price >= minPrice.Value);
                }

                if (maxPrice.HasValue)
                {
                    query = query.Where(p => p.Price <= maxPrice.Value);
                }

                if (isFeatured == true)
                {
                    query = query.Where(p => p.IsFeatured);
                }

                if (isOnSale == true)
                {
                    var now = DateTime.UtcNow;
                    query = query.Where(p => p.DiscountPercentage > 0 &&
                        (!p.DiscountStartDate.HasValue || p.DiscountStartDate <= now) &&
                        (!p.DiscountEndDate.HasValue || p.DiscountEndDate >= now));
                }

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                IOrderedQueryable<Product> orderedQuery;

                switch (sort?.ToLower())
                {
                    case "price_asc":
                        orderedQuery = query.OrderBy(p => p.Price);
                        break;
                    case "price_desc":
                        orderedQuery = query.OrderByDescending(p => p.Price);
                        break;
                    case "oldest":
                        orderedQuery = query.OrderBy(p => p.CreatedAt);
                        break;
                    case "name_asc":
                        orderedQuery = query.OrderBy(p => p.Name);
                        break;
                    case "name_desc":
                        orderedQuery = query.OrderByDescending(p => p.Name);
                        break;
                    case "discount":
                        orderedQuery = query.OrderByDescending(p => p.DiscountPercentage);
                        break;
                    case "popular":
                    case "rating":
                    default:
                        orderedQuery = query.OrderByDescending(p => p.CreatedAt);
                        break;
                }

                var productsList = await orderedQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                if (inStock == true)
                {
                    productsList = productsList.Where(p => p.IsInStock()).ToList();
                }

                productsList = sort?.ToLower() switch
                {
                    "popular" => productsList.OrderByDescending(p => p.GetTotalSoldQuantity()).ToList(),
                    "rating" => productsList.OrderByDescending(p => p.GetAverageRating()).ToList(),
                    _ => productsList
                };

                var products = productsList.Select(p => new ProductResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,
                    Sku = p.Sku,
                    ShortDescription = p.ShortDescription,
                    Price = p.Price,
                    CompareAtPrice = p.CompareAtPrice,
                    DiscountPercentage = p.DiscountPercentage,
                    HasActiveDiscount = p.HasActiveDiscount(),
                    DiscountedPrice = p.GetDiscountedPrice(),
                    IsFeatured = p.IsFeatured,
                    IsInStock = p.IsInStock(),
                    StockStatus = p.GetStockStatus().ToString(),
                    PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                        ?? p.Images.FirstOrDefault()?.ImageUrl,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category?.Name,
                    BrandId = p.BrandId,
                    BrandName = p.Brand?.Name,
                    CreatedAt = p.CreatedAt,
                    AverageRating = p.GetAverageRating(),
                    RatingsCount = p.GetRatingsCount()
                }).ToList();

                return Ok(new PaginatedResponse<ProductResponseDto>
                {
                    Data = products,
                    Pagination = new PaginationInfo
                    {
                        CurrentPage = page,
                        PageSize = pageSize,
                        TotalCount = totalCount,
                        TotalPages = totalPages,
                        HasNext = page < totalPages,
                        HasPrevious = page > 1
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching products");
                return StatusCode(500, new { message = "Error fetching products", error = ex.Message });
            }
        }

        // GET: api/products/on-sale
        [HttpGet("on-sale")]
        public async Task<IActionResult> GetOnSale([FromQuery] int limit = 8)
        {
            var cacheKey = $"on_sale_products_{limit}";

            if (!_cache.TryGetValue(cacheKey, out List<ProductResponseDto>? cachedProducts))
            {
                try
                {
                    var products = await _products
                        .Include(p => p.Category)
                        .Include(p => p.Brand)
                        .Include(p => p.Images)
                        .Include(p => p.Ratings)
                        .Include(p => p.Inventories)
                        .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted)
                        .ToListAsync();

                    var onSaleProducts = products
                        .Where(p => p.HasActiveDiscount())
                        .OrderByDescending(p => p.DiscountPercentage)
                        .Take(limit)
                        .Select(p => new ProductResponseDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Slug = p.Slug,
                            Sku = p.Sku,
                            ShortDescription = p.ShortDescription,
                            Price = p.Price,
                            CompareAtPrice = p.CompareAtPrice,
                            DiscountPercentage = p.DiscountPercentage,
                            HasActiveDiscount = p.HasActiveDiscount(),
                            DiscountedPrice = p.GetDiscountedPrice(),
                            IsFeatured = p.IsFeatured,
                            IsInStock = p.IsInStock(),
                            StockStatus = p.GetStockStatus().ToString(),
                            PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                                ?? p.Images.FirstOrDefault()?.ImageUrl,
                            CategoryId = p.CategoryId,
                            CategoryName = p.Category?.Name,
                            BrandId = p.BrandId,
                            BrandName = p.Brand?.Name,
                            CreatedAt = p.CreatedAt,
                            AverageRating = p.GetAverageRating(),
                            RatingsCount = p.GetRatingsCount()
                        })
                        .ToList();

                    _cache.Set(cacheKey, onSaleProducts, TimeSpan.FromMinutes(5));
                    cachedProducts = onSaleProducts;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Error fetching sale products", error = ex.Message });
                }
            }

            return Ok(cachedProducts);
        }

        // GET: api/products/featured
        [HttpGet("featured")]
        public async Task<IActionResult> GetFeatured([FromQuery] int limit = 8)
        {
            var cacheKey = $"featured_products_{limit}";

            if (!_cache.TryGetValue(cacheKey, out List<ProductResponseDto>? cachedProducts))
            {
                try
                {
                    var products = await _products
                        .Include(p => p.Category)
                        .Include(p => p.Brand)
                        .Include(p => p.Ratings)
                        .Include(p => p.Images)
                        .Include(p => p.Inventories)
                        .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted && p.IsFeatured)
                        .OrderByDescending(p => p.CreatedAt)
                        .Take(limit)
                        .Select(p => new ProductResponseDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Slug = p.Slug,
                            Sku = p.Sku,
                            ShortDescription = p.ShortDescription,
                            Price = p.Price,
                            CompareAtPrice = p.CompareAtPrice,
                            DiscountPercentage = p.DiscountPercentage,
                            HasActiveDiscount = p.HasActiveDiscount(),
                            DiscountedPrice = p.GetDiscountedPrice(),
                            IsFeatured = p.IsFeatured,
                            IsInStock = p.IsInStock(),
                            StockStatus = p.GetStockStatus().ToString(),
                            PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary) != null
                                ? p.Images.First(i => i.IsPrimary).ImageUrl
                                : p.Images.FirstOrDefault() != null
                                    ? p.Images.First().ImageUrl
                                    : null,
                            CategoryId = p.CategoryId,
                            CategoryName = p.Category != null ? p.Category.Name : null,
                            BrandId = p.BrandId,
                            BrandName = p.Brand != null ? p.Brand.Name : null,
                            CreatedAt = p.CreatedAt,
                            AverageRating = p.GetAverageRating(),
                            RatingsCount = p.GetRatingsCount()
                        })
                        .ToListAsync();

                    _cache.Set(cacheKey, products, TimeSpan.FromMinutes(5));
                    cachedProducts = products;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Error fetching featured products", error = ex.Message });
                }
            }

            return Ok(cachedProducts);
        }

        // GET: api/products/best-sellers
        [HttpGet("best-sellers")]
        public async Task<IActionResult> GetBestSellers([FromQuery] int limit = 8)
        {
            var cacheKey = $"best_sellers_{limit}";

            if (!_cache.TryGetValue(cacheKey, out List<ProductResponseDto>? cachedProducts))
            {
                try
                {
                    var products = await _products
                        .Include(p => p.Category)
                        .Include(p => p.Brand)
                        .Include(p => p.Ratings)
                        .Include(p => p.Images)
                        .Include(p => p.Inventories)
                        .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted)
                        .ToListAsync();

                    var bestSellers = products
                        .OrderByDescending(p => p.GetTotalSoldQuantity())
                        .Take(limit)
                        .Select(p => new ProductResponseDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Slug = p.Slug,
                            Sku = p.Sku,
                            ShortDescription = p.ShortDescription,
                            Price = p.Price,
                            CompareAtPrice = p.CompareAtPrice,
                            DiscountPercentage = p.DiscountPercentage,
                            HasActiveDiscount = p.HasActiveDiscount(),
                            DiscountedPrice = p.GetDiscountedPrice(),
                            IsFeatured = p.IsFeatured,
                            IsInStock = p.IsInStock(),
                            StockStatus = p.GetStockStatus().ToString(),
                            PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                                ?? p.Images.FirstOrDefault()?.ImageUrl,
                            CategoryId = p.CategoryId,
                            CategoryName = p.Category?.Name,
                            BrandId = p.BrandId,
                            BrandName = p.Brand?.Name,
                            CreatedAt = p.CreatedAt,
                            AverageRating = p.GetAverageRating(),
                            RatingsCount = p.GetRatingsCount(),
                            TotalSold = p.GetTotalSoldQuantity()
                        })
                        .ToList();

                    _cache.Set(cacheKey, bestSellers, TimeSpan.FromMinutes(10));
                    cachedProducts = bestSellers;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Error fetching best sellers", error = ex.Message });
                }
            }

            return Ok(cachedProducts);
        }

        // GET: api/products/new-arrivals
        [HttpGet("new-arrivals")]
        public async Task<IActionResult> GetNewArrivals([FromQuery] int limit = 8)
        {
            var cacheKey = $"new_arrivals_{limit}";

            if (!_cache.TryGetValue(cacheKey, out List<ProductResponseDto>? cachedProducts))
            {
                try
                {
                    var products = await _products
                        .Include(p => p.Category)
                        .Include(p => p.Brand)
                        .Include(p => p.Ratings)
                        .Include(p => p.Images)
                        .Include(p => p.Inventories)
                        .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted)
                        .OrderByDescending(p => p.CreatedAt)
                        .Take(limit)
                        .Select(p => new ProductResponseDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Slug = p.Slug,
                            Sku = p.Sku,
                            ShortDescription = p.ShortDescription,
                            Price = p.Price,
                            CompareAtPrice = p.CompareAtPrice,
                            DiscountPercentage = p.DiscountPercentage,
                            HasActiveDiscount = p.HasActiveDiscount(),
                            DiscountedPrice = p.GetDiscountedPrice(),
                            IsFeatured = p.IsFeatured,
                            IsInStock = p.IsInStock(),
                            StockStatus = p.GetStockStatus().ToString(),
                            PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary).ImageUrl
                                ?? p.Images.FirstOrDefault().ImageUrl,
                            CategoryId = p.CategoryId,
                            CategoryName = p.Category.Name,
                            BrandId = p.BrandId,
                            BrandName = p.Brand.Name,
                            CreatedAt = p.CreatedAt,
                            AverageRating = p.GetAverageRating(),
                            RatingsCount = p.GetRatingsCount()
                        })
                        .ToListAsync();

                    _cache.Set(cacheKey, products, TimeSpan.FromMinutes(5));
                    cachedProducts = products;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Error fetching new arrivals", error = ex.Message });
                }
            }

            return Ok(cachedProducts);
        }

        // GET: api/products/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var product = await _products
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Images)
                    .Include(p => p.Inventories)
                    .Include(p => p.Variants)
                    .Include(p => p.Tags)
                    .Include(p => p.Ratings)
                    .Include(p => p.Features)
                        .ThenInclude(pf => pf.Feature)
                    .FirstOrDefaultAsync(p => p.Id == id && p.IsActive && !p.IsDeleted);

                if (product == null)
                    return NotFound(new { message = "Product not found" });

                var response = new ProductDetailResponseDto
                {
                    Id = product.Id,
                    Name = product.Name,
                    Slug = product.Slug,
                    Sku = product.Sku,
                    ShortDescription = product.ShortDescription,
                    LongDescription = product.LongDescription,
                    Price = product.Price,
                    CompareAtPrice = product.CompareAtPrice,
                    DiscountPercentage = product.DiscountPercentage,
                    HasActiveDiscount = product.HasActiveDiscount(),
                    DiscountedPrice = product.GetDiscountedPrice(),
                    IsFeatured = product.IsFeatured,
                    IsInStock = product.IsInStock(),
                    StockStatus = product.GetStockStatus().ToString(),
                    StockMessage = product.GetDeliveryMessage(),
                    TotalStock = product.GetTotalAvailableStock(),
                    CategoryId = product.CategoryId,
                    CategoryName = product.Category?.Name,
                    BrandId = product.BrandId,
                    BrandName = product.Brand?.Name,
                    Images = product.Images.OrderBy(i => i.DisplayOrder).Select(i => new ProductImageDto
                    {
                        Id = i.Id,
                        ImageUrl = i.ImageUrl,
                        ThumbnailUrl = i.ThumbnailUrl,
                        MediumUrl = i.MediumUrl,
                        AltText = i.AltText,
                        IsPrimary = i.IsPrimary,
                        DisplayOrder = i.DisplayOrder
                    }).ToList(),
                    Variants = product.Variants.Select(v => new ProductVariantDto
                    {
                        Id = v.Id,
                        Sku = v.Sku,
                        VariantName = v.VariantName,
                        PriceAdjustment = v.PriceAdjustment,
                        Quantity = v.Quantity,
                        AvailableQuantity = v.AvailableQuantity,
                        AttributesJson = v.AttributesJson,
                        ImageUrl = v.ImageUrl
                    }).ToList(),
                    Tags = product.Tags.Select(t => t.Tag).ToList(),
                    Features = product.Features.Select(f => new ProductFeatureDto
                    {
                        FeatureName = f.Feature.Name,
                        Icon = f.Feature.Icon,
                        Description = f.Feature.Description,
                        Value = f.Value
                    }).ToList(),
                    Ratings = product.Ratings.OrderByDescending(r => r.CreatedAt).Select(r => new ProductRatingDto
                    {
                        Stars = r.Stars,
                        Comment = r.Comment,
                        ReviewerName = r.ReviewerName,
                        CreatedAt = r.CreatedAt
                    }).ToList(),
                    AverageRating = product.GetAverageRating(),
                    RatingsCount = product.GetRatingsCount(),
                    MetaTitle = product.MetaTitle,
                    MetaDescription = product.MetaDescription,
                    MetaKeywords = product.MetaKeywords,
                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching product", error = ex.Message });
            }
        }

        // GET: api/products/slug/{slug}
        [HttpGet("slug/{slug}")]
        public async Task<IActionResult> GetBySlug(string slug)
        {
            try
            {
                var product = await _products
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Images)
                    .Include(p => p.Inventories)
                    .Include(p => p.Variants)
                    .Include(p => p.Tags)
                    .Include(p => p.Ratings)
                    .Include(p => p.Features)
                        .ThenInclude(pf => pf.Feature)
                    .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive && !p.IsDeleted);

                if (product == null)
                    return NotFound(new { message = "Product not found" });

                var response = new ProductDetailResponseDto
                {
                    Id = product.Id,
                    Name = product.Name,
                    Slug = product.Slug,
                    Sku = product.Sku,
                    ShortDescription = product.ShortDescription,
                    LongDescription = product.LongDescription,
                    Price = product.Price,
                    CompareAtPrice = product.CompareAtPrice,
                    DiscountPercentage = product.DiscountPercentage,
                    HasActiveDiscount = product.HasActiveDiscount(),
                    DiscountedPrice = product.GetDiscountedPrice(),
                    IsFeatured = product.IsFeatured,
                    IsInStock = product.IsInStock(),
                    StockStatus = product.GetStockStatus().ToString(),
                    StockMessage = product.GetDeliveryMessage(),
                    TotalStock = product.GetTotalAvailableStock(),
                    CategoryId = product.CategoryId,
                    CategoryName = product.Category?.Name,
                    BrandId = product.BrandId,
                    BrandName = product.Brand?.Name,
                    Images = product.Images.OrderBy(i => i.DisplayOrder).Select(i => new ProductImageDto
                    {
                        Id = i.Id,
                        ImageUrl = i.ImageUrl,
                        ThumbnailUrl = i.ThumbnailUrl,
                        MediumUrl = i.MediumUrl,
                        AltText = i.AltText,
                        IsPrimary = i.IsPrimary,
                        DisplayOrder = i.DisplayOrder
                    }).ToList(),
                    Variants = product.Variants.Select(v => new ProductVariantDto
                    {
                        Id = v.Id,
                        Sku = v.Sku,
                        VariantName = v.VariantName,
                        PriceAdjustment = v.PriceAdjustment,
                        Quantity = v.Quantity,
                        AvailableQuantity = v.AvailableQuantity,
                        AttributesJson = v.AttributesJson,
                        ImageUrl = v.ImageUrl
                    }).ToList(),
                    Tags = product.Tags.Select(t => t.Tag).ToList(),
                    Features = product.Features.Select(f => new ProductFeatureDto
                    {
                        FeatureName = f.Feature.Name,
                        Icon = f.Feature.Icon,
                        Description = f.Feature.Description,
                        Value = f.Value
                    }).ToList(),
                    Ratings = product.Ratings.OrderByDescending(r => r.CreatedAt).Select(r => new ProductRatingDto
                    {
                        Stars = r.Stars,
                        Comment = r.Comment,
                        ReviewerName = r.ReviewerName,
                        CreatedAt = r.CreatedAt
                    }).ToList(),
                    AverageRating = product.GetAverageRating(),
                    RatingsCount = product.GetRatingsCount(),
                    MetaTitle = product.MetaTitle,
                    MetaDescription = product.MetaDescription,
                    MetaKeywords = product.MetaKeywords,
                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching product", error = ex.Message });
            }
        }

        // GET: api/products/related/{productId}
        [HttpGet("related/{productId}")]
        public async Task<IActionResult> GetRelatedProducts(int productId, [FromQuery] int limit = 4)
        {
            var cacheKey = $"related_products_{productId}_{limit}";

            if (!_cache.TryGetValue(cacheKey, out List<ProductResponseDto>? cachedProducts))
            {
                try
                {
                    var product = await _products.FirstOrDefaultAsync(p => p.Id == productId);
                    if (product == null)
                        return NotFound(new { message = "Product not found" });

                    var products = await _products
                        .Include(p => p.Ratings)
                        .Include(p => p.Images)
                        .Include(p => p.Inventories)
                        .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted && p.Id != productId)
                        .Where(p => p.CategoryId == product.CategoryId || p.BrandId == product.BrandId)
                        .ToListAsync();

                    var relatedProducts = products
                        .OrderByDescending(p => p.GetAverageRating())
                        .ThenByDescending(p => p.GetTotalSoldQuantity())
                        .Take(limit)
                        .Select(p => new ProductResponseDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Slug = p.Slug,
                            Price = p.Price,
                            DiscountPercentage = p.DiscountPercentage,
                            DiscountedPrice = p.GetDiscountedPrice(),
                            PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                                ?? p.Images.FirstOrDefault()?.ImageUrl,
                            IsInStock = p.IsInStock(),
                            AverageRating = p.GetAverageRating(),
                            StockStatus = p.GetStockStatus().ToString()
                        })
                        .ToList();

                    _cache.Set(cacheKey, relatedProducts, TimeSpan.FromMinutes(30));
                    cachedProducts = relatedProducts;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Error fetching related products", error = ex.Message });
                }
            }

            return Ok(cachedProducts);
        }

        // GET: api/products/search
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string q, [FromQuery] int limit = 20)
        {
            if (string.IsNullOrWhiteSpace(q))
                return BadRequest(new { message = "Search query is required" });

            try
            {
                var results = await _products
                    .Where(p => (p.Name.Contains(q) ||
                                p.Sku.Contains(q) ||
                                (p.ShortDescription != null && p.ShortDescription.Contains(q))) &&
                                p.IsPublished && !p.IsDeleted && p.IsActive)
                    .Take(limit)
                    .Select(p => new ProductSearchDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Slug = p.Slug,
                        Sku = p.Sku,
                        Price = p.Price,
                        DiscountedPrice = p.GetDiscountedPrice(),
                        PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary) != null
                            ? p.Images.First(i => i.IsPrimary).ImageUrl
                            : p.Images.FirstOrDefault() != null
                                ? p.Images.First().ImageUrl
                                : null
                    })
                    .ToListAsync();

                return Ok(new { query = q, count = results.Count, results });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error searching products", error = ex.Message });
            }
        }

        // GET: api/products/filters
        [HttpGet("filters")]
        public async Task<IActionResult> GetFilterOptions()
        {
            var cacheKey = "product_filters";

            if (!_cache.TryGetValue(cacheKey, out ProductFilterOptionsDto? cachedFilters))
            {
                try
                {
                    var products = await _products
                        .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted)
                        .Include(p => p.Ratings)
                        .Include(p => p.Category)
                        .Include(p => p.Brand)
                        .ToListAsync();

                    var filters = new ProductFilterOptionsDto
                    {
                        MinPrice = products.Min(p => p.Price),
                        MaxPrice = products.Max(p => p.Price),
                        Categories = products
                            .Where(p => p.Category != null)
                            .GroupBy(p => p.CategoryId)
                            .Select(g => new FilterCategoryDto
                            {
                                Id = g.Key ?? 0,
                                Name = g.First().Category?.Name ?? string.Empty,
                                Slug = g.First().Category?.Slug ?? string.Empty,
                                Count = g.Count()
                            })
                            .OrderBy(c => c.Name)
                            .ToList(),
                        Brands = products
                            .Where(p => p.Brand != null)
                            .GroupBy(p => p.BrandId)
                            .Select(g => new FilterBrandDto
                            {
                                Id = g.Key ?? 0,
                                Name = g.First().Brand?.Name ?? string.Empty,
                                Count = g.Count()
                            })
                            .OrderBy(b => b.Name)
                            .ToList(),
                        PriceRanges = new List<PriceRangeDto>
                        {
                            new() { Label = "Under $25", Min = 0, Max = 25 },
                            new() { Label = "$25 - $50", Min = 25, Max = 50 },
                            new() { Label = "$50 - $100", Min = 50, Max = 100 },
                            new() { Label = "$100 - $200", Min = 100, Max = 200 },
                            new() { Label = "Over $200", Min = 200, Max = null }
                        }
                    };

                    _cache.Set(cacheKey, filters, TimeSpan.FromHours(1));
                    cachedFilters = filters;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Error fetching filter options", error = ex.Message });
                }
            }

            return Ok(cachedFilters);
        }

        // POST: api/products/{id}/rate
        [HttpPost("{id}/rate")]
        public async Task<IActionResult> RateProduct(int id, [FromBody] ProductRatingRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var product = await _products.FirstOrDefaultAsync(p => p.Id == id);
                if (product == null)
                    return NotFound(new { message = "Product not found" });

                var rating = new ProductRating
                {
                    ProductId = id,
                    Stars = request.Stars,
                    Comment = request.Comment,
                    ReviewerName = string.IsNullOrWhiteSpace(request.ReviewerName) ? "Anonymous" : request.ReviewerName,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<ProductRating>().AddAsync(rating);
                await _unitOfWork.SaveChangesAsync();

                // مسح الكاش للمنتج
                _cache.Remove($"featured_products_*");
                _cache.Remove($"best_sellers_*");
                _cache.Remove($"on_sale_products_*");

                return Ok(new
                {
                    message = "Rating submitted successfully",
                    averageRating = product.GetAverageRating(),
                    ratingsCount = product.GetRatingsCount() + 1
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error submitting rating", error = ex.Message });
            }
        }
        // GET: api/products/advanced-search
        [HttpGet("advanced-search")]
        public async Task<IActionResult> AdvancedSearch(
            [FromQuery] string? q,
            [FromQuery] int? categoryId,
            [FromQuery] int? brandId,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] bool? inStock,
            [FromQuery] bool? isOnSale,
            [FromQuery] string? sort = "relevance",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var query = _products
                    .Include(p => p.Images)
                    .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted);

                // تطبيق فلتر البحث
                if (!string.IsNullOrWhiteSpace(q))
                {
                    query = query.Where(p => p.Name.Contains(q) ||
                                            p.Sku.Contains(q) ||
                                            (p.ShortDescription != null && p.ShortDescription.Contains(q)));
                }

                if (categoryId.HasValue)
                    query = query.Where(p => p.CategoryId == categoryId.Value);

                if (brandId.HasValue)
                    query = query.Where(p => p.BrandId == brandId.Value);

                if (minPrice.HasValue)
                    query = query.Where(p => p.Price >= minPrice.Value);

                if (maxPrice.HasValue)
                    query = query.Where(p => p.Price <= maxPrice.Value);

                if (isOnSale == true)
                {
                    var now = DateTime.UtcNow;
                    query = query.Where(p => p.DiscountPercentage > 0 &&
                        (!p.DiscountStartDate.HasValue || p.DiscountStartDate <= now) &&
                        (!p.DiscountEndDate.HasValue || p.DiscountEndDate >= now));
                }

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                // تطبيق الترتيب
                IOrderedQueryable<Product> orderedQuery;
                switch (sort?.ToLower())
                {
                    case "price_asc":
                        orderedQuery = query.OrderBy(p => p.Price);
                        break;
                    case "price_desc":
                        orderedQuery = query.OrderByDescending(p => p.Price);
                        break;
                    case "name_asc":
                        orderedQuery = query.OrderBy(p => p.Name);
                        break;
                    case "name_desc":
                        orderedQuery = query.OrderByDescending(p => p.Name);
                        break;
                    case "newest":
                        orderedQuery = query.OrderByDescending(p => p.CreatedAt);
                        break;
                    case "relevance":
                    default:
                        orderedQuery = query.OrderByDescending(p => p.CreatedAt);
                        break;
                }

                var productsList = await orderedQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                if (inStock == true)
                    productsList = productsList.Where(p => p.IsInStock()).ToList();

                var results = productsList.Select(p => new ProductSearchDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,
                    Sku = p.Sku,
                    Price = p.Price,
                    DiscountedPrice = p.GetDiscountedPrice(),
                    PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                        ?? p.Images.FirstOrDefault()?.ImageUrl
                }).ToList();

                return Ok(new
                {
                    query = q,
                    count = results.Count,
                    totalCount = totalCount,
                    totalPages = totalPages,
                    currentPage = page,
                    results = results
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in advanced search");
                return StatusCode(500, new { message = "Error performing search", error = ex.Message });
            }
        }
        // POST: api/products/clear-cache
        [HttpPost("clear-cache")]
        public IActionResult ClearCache()
        {
            // ملاحظة: هذا الـ Endpoint قد يكون محمياً بـ Authorization في التطبيق الحقيقي
            _cache.Dispose();
            return Ok(new { message = "Cache cleared successfully" });
        }

        // GET: api/products/search-suggestions
        [HttpGet("search-suggestions")]
        public async Task<IActionResult> GetSearchSuggestions([FromQuery] string q, [FromQuery] int limit = 10)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
                return Ok(new { suggestions = new List<string>(), products = new List<ProductSearchDto>() });

            try
            {
                var searchTerm = q.ToLower();

                // جلب اقتراحات أسماء المنتجات
                var productNameSuggestions = await _products
                    .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted &&
                                p.Name.ToLower().Contains(searchTerm))
                    .Take(limit)
                    .Select(p => p.Name)
                    .Distinct()
                    .ToListAsync();

                // جلب اقتراحات SKU
                var skuSuggestions = await _products
                    .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted &&
                                p.Sku.ToLower().Contains(searchTerm))
                    .Take(5)
                    .Select(p => p.Sku)
                    .Distinct()
                    .ToListAsync();

                // جلب المنتجات للعرض المباشر
                var products = await _products
                    .Include(p => p.Images)
                    .Where(p => p.IsActive && p.IsPublished && !p.IsDeleted &&
                                (p.Name.ToLower().Contains(searchTerm) ||
                                 p.Sku.ToLower().Contains(searchTerm) ||
                                 (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(searchTerm))))
                    .Take(limit)
                    .Select(p => new ProductSearchDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Slug = p.Slug,
                        Sku = p.Sku,
                        Price = p.Price,
                        DiscountedPrice = p.GetDiscountedPrice(),
                        PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary).ImageUrl
                            ?? p.Images.FirstOrDefault().ImageUrl
                    })
                    .ToListAsync();

                // دمج الاقتراحات
                var allSuggestions = productNameSuggestions
                    .Concat(skuSuggestions)
                    .Distinct()
                    .Take(limit)
                    .ToList();

                return Ok(new
                {
                    suggestions = allSuggestions,
                    products = products,
                    hasMore = products.Count >= limit
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting search suggestions");
                return Ok(new { suggestions = new List<string>(), products = new List<ProductSearchDto>() });
            }
        }
    }

    // ==================== DTOs ====================

    public class ProductResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public decimal Price { get; set; }
        public decimal CompareAtPrice { get; set; }
        public decimal DiscountPercentage { get; set; }
        public bool HasActiveDiscount { get; set; }
        public decimal DiscountedPrice { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsInStock { get; set; }
        public string StockStatus { get; set; } = string.Empty;
        public string? PrimaryImageUrl { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int? BrandId { get; set; }
        public string? BrandName { get; set; }
        public DateTime CreatedAt { get; set; }
        public double AverageRating { get; set; }
        public int RatingsCount { get; set; }
        public int TotalSold { get; set; }
    }

    public class ProductDetailResponseDto : ProductResponseDto
    {
        public string? LongDescription { get; set; }
        public string StockMessage { get; set; } = string.Empty;
        public int TotalStock { get; set; }
        public List<ProductImageDto> Images { get; set; } = new();
        public List<ProductVariantDto> Variants { get; set; } = new();
        public List<string> Tags { get; set; } = new();
        public List<ProductFeatureDto> Features { get; set; } = new();
        public List<ProductRatingDto> Ratings { get; set; } = new();
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class ProductImageDto
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public string? MediumUrl { get; set; }
        public string? AltText { get; set; }
        public bool IsPrimary { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class ProductVariantDto
    {
        public int Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string? VariantName { get; set; }
        public decimal PriceAdjustment { get; set; }
        public int Quantity { get; set; }
        public int AvailableQuantity { get; set; }
        public string? AttributesJson { get; set; }
        public string? ImageUrl { get; set; }
    }

    public class ProductFeatureDto
    {
        public string FeatureName { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Description { get; set; }
        public string? Value { get; set; }
    }

    public class ProductRatingDto
    {
        public int Stars { get; set; }
        public string? Comment { get; set; }
        public string? ReviewerName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ProductSearchDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal DiscountedPrice { get; set; }
        public string? PrimaryImageUrl { get; set; }
    }

    public class ProductRatingRequest
    {
        [Range(1, 5, ErrorMessage = "Stars must be between 1 and 5")]
        public int Stars { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }

        [MaxLength(200)]
        public string? ReviewerName { get; set; }
    }

    public class PaginatedResponse<T>
    {
        public List<T> Data { get; set; } = new();
        public PaginationInfo Pagination { get; set; } = new();
    }

    public class PaginationInfo
    {
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasNext { get; set; }
        public bool HasPrevious { get; set; }
    }

    public class ProductFilterOptionsDto
    {
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public List<FilterCategoryDto> Categories { get; set; } = new();
        public List<FilterBrandDto> Brands { get; set; } = new();
        public List<PriceRangeDto> PriceRanges { get; set; } = new();
    }

    public class FilterCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class FilterBrandDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class PriceRangeDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Min { get; set; }
        public decimal? Max { get; set; }
    }
}