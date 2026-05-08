using DebugOman.Application.DTOs.Products;
using DebugOman.Application.DTOs.Products.DebugOman.API.DTOs;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {

        private readonly IUnitOfWork _unitOfWork;

        public ProductsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }


        // ============================
        // GET ALL
        // ============================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _unitOfWork.Repository<Product>()
                .Query()
                .Include(i=>i.Inventories)
                .Include(i=>i.Category)
                .Include(i=>i.Ratings)
                .ToListAsync();

            if (products == null)
                return Ok(new List<ProductDto>());

            var result = products
                .Where(p => p != null && p.IsPublished && !p.IsDeleted)
                .Select(Map)
                .ToList();

            return Ok(result);
        }

        // ============================
        // FEATURED
        // ============================
        [HttpGet("featured")]
        public async Task<IActionResult> GetFeatured()
        {
            var products = await _unitOfWork.Repository<Product>()
                            .Query()
                .Include(i => i.Category)
                .Include(i => i.Images)
.Include(p => p.Features)
    .ThenInclude(pf => pf.Feature)
                            .Include(i => i.Inventories)
                            .Include(i => i.Ratings)
                            .ToListAsync();

            if (products == null)
                return Ok(new List<ProductDto>());

            var result = products
                .Where(p => p != null && p.IsFeatured && p.IsPublished && !p.IsDeleted)
                .OrderByDescending(p => p.GetRatingsCount())
                .Take(8)
                .Select(Map)
                .ToList();

            return Ok(result);
        }

        // ============================
        // BY CATEGORY
        // ============================
        [HttpGet("by-category")]
        public async Task<IActionResult> GetByCategory(string category)
        {
            var products = await _unitOfWork.Repository<Product>()
                            .Query()
                .Include(i => i.Category)
.Include(p => p.Features)
    .ThenInclude(pf => pf.Feature)
                            .Include(i => i.Inventories)
                            .Include(i => i.Ratings)
                            .ToListAsync();

            if (products == null)
                return Ok(new List<ProductDto>());

            var result = products
                .Where(p =>
                    p != null &&
                    p.Category != null &&
                    p.Category.Name == category &&
                    p.IsPublished &&
                    !p.IsDeleted)
                .Take(8)
                .Select(Map)
                .ToList();

            return Ok(result);
        }

        // ============================
        // BEST SELLERS
        // ============================
        [HttpGet("best-sellers")]
        public async Task<IActionResult> GetBestSellers()
        {
            var products = await _unitOfWork.Repository<Product>()
                            .Query()
                .Include(i => i.Category)
.Include(p => p.Features)
    .ThenInclude(pf => pf.Feature)
                            .Include(i => i.Inventories)
                            .Include(i => i.Ratings)
                            .ToListAsync();

            if (products == null)
                return Ok(new List<ProductDto>());

            var result = products
                .Where(p => p != null && p.IsPublished && !p.IsDeleted)
                .OrderByDescending(p => p.GetRatingsCount())
                .Take(8)
                .Select(Map)
                .ToList();

            return Ok(result);
        }

        // ============================
        // NEW ARRIVALS
        // ============================
        [HttpGet("new")]
        public async Task<IActionResult> GetNewArrivals()
        {
            var products = await _unitOfWork.Repository<Product>()
                            .Query()
                .Include(i => i.Category)
.Include(p => p.Features)
    .ThenInclude(pf => pf.Feature)
    .Include(i => i.Inventories)
                            .Include(i => i.Ratings)
                            .ToListAsync();
            if (products == null)
                return Ok(new List<ProductDto>());

            var result = products
                .Where(p => p != null && p.IsPublished && !p.IsDeleted)
                .OrderByDescending(p => p.CreatedAt)
                .Take(8)
                .Select(Map)
                .ToList();

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _unitOfWork.Repository<Product>()
                .Query()
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Include(p => p.Tags)
                .Include(p => p.Ratings)
                .Include(p => p.Inventories)
                .Include(p => p.Features)
                    .ThenInclude(f => f.Feature)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            return Ok(MapFull(product));
        }

        // ============================
        // SEARCH
        // ============================
        [HttpGet("search")]
        public async Task<IActionResult> Search(string query)
        {
            var products = await _unitOfWork.Repository<Product>().Query()
                .Include(i => i.Category)
                .Include(i => i.Images)
                .ToListAsync();

            if (products == null)
                return Ok(new List<ProductDto>());

            query = query?.ToLower() ?? "";

            var result = products
                .Where(p =>
                    p != null &&
                    (
                        (p.Name != null && p.Name.ToLower().Contains(query)) ||
                        (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(query))
                    ))
                .Select(Map)
                .ToList();

            return Ok(result);
        }
        [HttpGet("filtered")]
        public async Task<IActionResult> GetFilteredProducts(
         [FromQuery] string? search,
         [FromQuery] string? category,
         [FromQuery] int page = 1,
         [FromQuery] int pageSize = 12,
         [FromQuery] string? sortBy = "newest",
         [FromQuery] decimal? minPrice = null,
         [FromQuery] decimal? maxPrice = null,
         [FromQuery] string? stockStatus = null)  // إضافة فلتر حالة المنتج
        {
            var query = _unitOfWork.Repository<Product>()
                .Query()
                .Include(p => p.Category)
                .Include(p => p.Inventories)
                .Include(p => p.Features)
                  .ThenInclude(pf => pf.Feature)
                .Include(p => p.Ratings)
                .Include(p => p.Images)
                .Where(p => p.IsPublished && !p.IsDeleted);

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(p =>
                    (p.Name != null && p.Name.ToLower().Contains(searchLower)) ||
                    (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(searchLower)));
            }

            // Apply category filter
            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                query = query.Where(p => p.Category != null && p.Category.Name == category);
            }

            // Get all products matching search and category
            var products = await query.ToListAsync();

            // Calculate discounted prices and filter by price range
            var productsWithDetails = products.Select(p => new
            {
                Product = p,
                DiscountedPrice = p.GetDiscountedPrice(),
                AverageRating = p.GetAverageRating(),
                RatingsCount = p.GetRatingsCount(),
                StockStatus = p.GetStockStatus()  // إضافة حالة المخزون
            }).ToList();

            // Apply price filter
            if (minPrice.HasValue && minPrice.Value > 0)
            {
                productsWithDetails = productsWithDetails.Where(x => x.DiscountedPrice >= minPrice.Value).ToList();
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                productsWithDetails = productsWithDetails.Where(x => x.DiscountedPrice <= maxPrice.Value).ToList();
            }

            // Apply stock status filter
            if (!string.IsNullOrWhiteSpace(stockStatus) && stockStatus != "All")
            {
                if (Enum.TryParse<StockStatus>(stockStatus, true, out var status))
                {
                    productsWithDetails = productsWithDetails
                        .Where(x => x.StockStatus == status)
                        .ToList();
                }
            }

            // Apply sorting
            productsWithDetails = sortBy switch
            {
                "price_asc" => productsWithDetails.OrderBy(x => x.DiscountedPrice).ToList(),
                "price_desc" => productsWithDetails.OrderByDescending(x => x.DiscountedPrice).ToList(),
                "popular" => productsWithDetails.OrderByDescending(x => x.RatingsCount).ToList(),
                "rating" => productsWithDetails.OrderByDescending(x => x.AverageRating).ToList(),
                "newest" => productsWithDetails.OrderByDescending(x => x.Product.CreatedAt).ToList(),
                _ => productsWithDetails.OrderByDescending(x => x.Product.CreatedAt).ToList()
            };

            var totalCount = productsWithDetails.Count;
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // Apply pagination
            var pagedProducts = productsWithDetails
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => x.Product)
                .ToList();

            var result = pagedProducts.Select(Map).ToList();

            return Ok(new
            {
                Products = result,
                TotalCount = totalCount,
                TotalPages = totalPages,
                CurrentPage = page,
                PageSize = pageSize
            });
        }

        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<string>>> GetCategories()
        {
            var categories = await _unitOfWork.Repository<Category>()
                .Query()
                .Where(c => c.Products.Any(p => p.IsPublished && !p.IsDeleted))
                .Select(c => c.Name)
                .Distinct()
                .ToListAsync();

            return Ok(categories);
        }


        [HttpGet("{id}/related")]
        public async Task<IActionResult> GetRelatedProducts(int id)
        {
            var product = await _unitOfWork.Repository<Product>()
                .Query()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            var related = await _unitOfWork.Repository<Product>()
                .Query()
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Ratings)
                .Where(p => p.Id != id &&
                            p.CategoryId == product.CategoryId &&
                            p.IsPublished &&
                            !p.IsDeleted)
                .OrderByDescending(p => p.GetAverageRating())
                .Take(8)
                .ToListAsync();

            return Ok(related.Select(p => Map(p)));
        }
        // ============================
        // SAFE MAPPER (NO dynamic)
        // ============================
        private ProductDto Map(Product p)
        {
            var stockStatus = p.GetStockStatus();

            return new ProductDto
            {
                Id = p.Id,
                Name = p.Name ?? "",
                Sku = p.Sku ?? "",
                Slug = p.Slug ?? "",
                Price = p.GetDiscountedPrice(),
                OldPrice = p.HasActiveDiscount() ? p.Price : null,
                Image = p.GetPrimaryImageUrl() ?? "",
                ThumbnailUrl = p.GetPrimaryThumbnailUrl(),
                Category = p.Category?.Name ?? "General",
                Rating = p.GetAverageRating(),
                Reviews = p.GetRatingsCount(),
                Stock = p.GetTotalAvailableStock(),
                Description = p.ShortDescription ?? "",

                // حقول المخزون الجديدة
                StockStatus = stockStatus.ToString(),
                DeliveryMessage = p.GetDeliveryMessage(),
                IsInStock = p.IsInStock(),
                IsLowStock = p.IsLowStock(),
                CanBeOrdered = p.CanBeOrdered(),

                Features = p.Features?
                    .Where(f => f?.Feature != null)
                    .Select(f => new ProductFeatureDto
                    {
                        Name = f.Feature.Name ?? "",
                        Icon = f.Feature.Icon ?? "",
                        Value = f.Value ?? ""
                    })
                    .ToList() ?? new List<ProductFeatureDto>()
            };
        }


        private ProductDetailsDto MapFull(Product product)
        {
            return new ProductDetailsDto
            {
                Id = product.Id,
                Sku = product.Sku,
                Name = product.Name,
                Slug = product.Slug,
                ShortDescription = product.ShortDescription,
                LongDescription = product.LongDescription,

                // السعر والخصم
                Price = product.GetDiscountedPrice(),
                OldPrice = product.HasActiveDiscount() ? product.Price : null,
                CompareAtPrice = product.CompareAtPrice,
                CostPerUnit = product.CostPerUnit,
                DiscountPercentage = product.DiscountPercentage,
                DiscountStartDate = product.DiscountStartDate,
                DiscountEndDate = product.DiscountEndDate,
                HasActiveDiscount = product.HasActiveDiscount(),

                // الحالة
                Condition = product.Condition.ToString(),
                IsActive = product.IsActive,
                IsPublished = product.IsPublished,
                IsFeatured = product.IsFeatured,
                IsDigital = product.IsDigital,
                AllowPreOrder = product.AllowPreOrder,
                AllowBackOrder = product.AllowBackOrder,

                // التصنيف والعلامة التجارية
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? "Uncategorized",
                BrandId = product.BrandId,
                BrandName = product.Brand?.Name ?? "No Brand",

                // التقييمات
                AverageRating = product.GetAverageRating(),
                RatingsCount = product.GetRatingsCount(),
                Ratings = product.Ratings?.Select(r => new ProductRatingDto
                {
                    Id = r.Id,
                    Stars = r.Stars,
                    Comment = r.Comment,
                    ReviewerName = r.ReviewerName,
                    CreatedAt = r.CreatedAt
                }).ToList() ?? new(),

                // المخزون
                TotalAvailableStock = product.GetTotalAvailableStock(),
                TotalQuantity = product.GetTotalQuantity(),
                TotalReservedQuantity = product.GetTotalReservedQuantity(),
                TotalSoldQuantity = product.GetTotalSoldQuantity(),
                StockStatus = product.GetStockStatus().ToString(),
                IsInStock = product.IsInStock(),
                IsLowStock = product.IsLowStock(),
                DeliveryMessage = product.GetDeliveryMessage(),
                Inventories = product.Inventories?.Select(i => new InventoryDto
                {
                    Id = i.Id,
                    Quantity = i.Quantity,
                    AvailableQuantity = i.AvailableQuantity,
                    ReservedQuantity = i.ReservedQuantity,
                    SoldQuantity = i.SoldQuantity,
                    MinimumStockThreshold = i.MinimumStockThreshold
                }).ToList() ?? new(),

                // الصور
                PrimaryImageUrl = product.GetPrimaryImageUrl(),
                PrimaryThumbnailUrl = product.GetPrimaryThumbnailUrl(),
                Images = product.Images?
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => new ProductImageDto
                    {
                        Id = i.Id,
                        ImageUrl = i.ImageUrl,
                        ThumbnailUrl = i.ThumbnailUrl,
                        MediumUrl = i.MediumUrl,
                        AltText = i.AltText,
                        DisplayOrder = i.DisplayOrder,
                        IsPrimary = i.IsPrimary
                    }).ToList() ?? new(),

                // المتغيرات
                Variants = product.Variants?.Select(v => new ProductVariantDto
                {
                    Id = v.Id,
                    Sku = v.Sku,
                    VariantName = v.VariantName,
                    AttributesJson = v.AttributesJson,
                    PriceAdjustment = v.PriceAdjustment,
                    Quantity = v.Quantity,
                    ImageUrl = v.ImageUrl
                }).ToList() ?? new(),

                // العلامات
                Tags = product.Tags?.Select(t => t.Tag).ToList() ?? new(),

                // الميزات
                Features = product.Features?
                    .Where(pf => pf.Feature != null)
                    .Select(pf => new ProductFeatureDto
                    {
                        Name = pf.Feature.Name,
                        Icon = pf.Feature.Icon,
                        Value = pf.Value,
                    }).ToList() ?? new(),

                // SEO
                MetaTitle = product.MetaTitle,
                MetaDescription = product.MetaDescription,
                MetaKeywords = product.MetaKeywords,

                // بيانات الإنشاء والتحديث
                CreatedBy = product.CreatedBy,
                UpdatedBy = product.UpdatedBy,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            };
        }

    }

}