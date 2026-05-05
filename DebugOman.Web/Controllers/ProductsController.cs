using DebugOman.Application.DTOs.Products;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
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