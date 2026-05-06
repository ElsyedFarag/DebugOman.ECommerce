using DebugOman.Application.DTOs.Products;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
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

        // ============================
        // GET BY ID
        // ============================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _unitOfWork.Repository<Product>()
                            .Query()
                            .Include(i => i.Inventories)
                            .Include(i => i.Ratings)
                .Include(i => i.Category)

                            .FirstOrDefaultAsync(x=>x.Id == id);
            if (product == null)
                return NotFound();

            return Ok(Map(product));
        }

        // ============================
        // SEARCH
        // ============================
        [HttpGet("search")]
        public async Task<IActionResult> Search(string query)
        {
            var products = await _unitOfWork.Repository<Product>().Query()
                .Include(i => i.Category).Include(i => i.Inventories).Include(i => i.Ratings).ToListAsync();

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
            [FromQuery] decimal? maxPrice = null)
        {
            var query = _unitOfWork.Repository<Product>()
                .Query()
                .Include(p => p.Category)
                .Include(p => p.Inventories)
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
            var productsWithPrice = products.Select(p => new
            {
                Product = p,
                DiscountedPrice = p.GetDiscountedPrice(),
                AverageRating = p.GetAverageRating(),
                RatingsCount = p.GetRatingsCount()
            }).ToList();

            // Apply price filter (using calculated discounted price)
            if (minPrice.HasValue && minPrice.Value > 0)
            {
                productsWithPrice = productsWithPrice.Where(x => x.DiscountedPrice >= minPrice.Value).ToList();
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                productsWithPrice = productsWithPrice.Where(x => x.DiscountedPrice <= maxPrice.Value).ToList();
            }

            // Apply sorting
            productsWithPrice = sortBy switch
            {
                "price_asc" => productsWithPrice.OrderBy(x => x.DiscountedPrice).ToList(),
                "price_desc" => productsWithPrice.OrderByDescending(x => x.DiscountedPrice).ToList(),
                "popular" => productsWithPrice.OrderByDescending(x => x.RatingsCount).ToList(),
                "rating" => productsWithPrice.OrderByDescending(x => x.AverageRating).ToList(),
                "newest" => productsWithPrice.OrderByDescending(x => x.Product.CreatedAt).ToList(),
                _ => productsWithPrice.OrderByDescending(x => x.Product.CreatedAt).ToList()
            };

            var totalCount = productsWithPrice.Count;
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // Apply pagination
            var pagedProducts = productsWithPrice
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
        // ============================
        // SAFE MAPPER (NO dynamic)
        // ============================
        private ProductDto Map(Product p)
        {
            return new ProductDto
            {
                Id = p.Id,
                Name = p.Name ?? "",
                Price = p.GetDiscountedPrice(),
                OldPrice = p.HasActiveDiscount() ? p.Price : null,
                Image = p.GetPrimaryImageUrl() ?? "",
                Category = p.Category?.Name ?? "General",
                Rating = p.GetAverageRating(),
                Reviews = p.GetRatingsCount(),
                Stock = p.GetTotalAvailableStock(),
                Description = p.ShortDescription ?? ""
            };
        }
    }

}