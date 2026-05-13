// Controllers/WishlistController.cs

using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WishlistController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IQueryable<Wishlist> _wishlists;
        private readonly IQueryable<WishlistItem> _wishlistItems;

        public WishlistController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
            _wishlists = _unitOfWork.Repository<Wishlist>().Query();
            _wishlistItems = _unitOfWork.Repository<WishlistItem>().Query();
        }

        // GET: api/wishlist/{customerId}
        [HttpGet("{customerId}")]
        public async Task<IActionResult> GetWishlist(string customerId)
        {
            try
            {
                var wishlist = await _wishlists
                    .Include(w => w.Items)
                        .ThenInclude(i => i.Product)
                            .ThenInclude(p => p.Images)
                        .Include(i => i.Items)
                            .ThenInclude(p => p.Product)
                              .ThenInclude(i=>i.Inventories)
                    .FirstOrDefaultAsync(w => w.CustomerId == customerId);

                if (wishlist == null)
                {
                    return Ok(new { items = new List<object>(), count = 0 });
                }

                var wishlistDto = new
                {
                    id = wishlist.Id,
                    items = wishlist.Items.Select(item => new
                    {
                        id = item.Id,
                        productId = item.ProductId,
                        name = item.ProductNameSnapshot,
                        sku = item.VariantSkuSnapshot ?? item.Product?.Sku,
                        price = item.PriceSnapshot,
                        originalPrice = item.Product?.Price ?? item.PriceSnapshot,
                        imageUrl = item.Product?.Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                            ?? item.Product?.Images?.FirstOrDefault()?.ImageUrl,
                        variantName = item.VariantNameSnapshot,
                        variantId = item.VariantId,
                        hasActiveDiscount = item.Product?.HasActiveDiscount() ?? false,
                        discountPercentage = item.Product?.DiscountPercentage ?? 0,
                        discountedPrice = item.Product?.GetDiscountedPrice() ?? item.PriceSnapshot,
                        inStock = item.Product?.IsInStock() ?? false
                    }).ToList(),
                    count = wishlist.Items.Count
                };

                return Ok(wishlistDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching wishlist", error = ex.Message });
            }
        }

        // POST: api/wishlist/add
        [HttpPost("add")]
        public async Task<IActionResult> AddToWishlist([FromBody] AddToWishlistRequest request)
        {
            try
            {
                var wishlist = await _wishlists
                    .Include(w => w.Items)
                    .FirstOrDefaultAsync(w => w.CustomerId == request.CustomerId);

                if (wishlist == null)
                {
                    wishlist = new Wishlist
                    {
                        CustomerId = request.CustomerId,
                        CreatedAt = DateTime.UtcNow,
                        Items = new List<WishlistItem>()
                    };
                    await _unitOfWork.Repository<Wishlist>().AddAsync(wishlist);
                    await _unitOfWork.SaveChangesAsync();
                }

                // التحقق من وجود المنتج مسبقاً
                var existingItem = wishlist.Items.FirstOrDefault(i =>
                    i.ProductId == request.ProductId &&
                    i.VariantId == request.VariantId);

                if (existingItem != null)
                {
                    return Ok(new { success = false, message = "Item already in wishlist" });
                }

                var product = await _unitOfWork.Repository<Product>()
                    .Query()
                    .Include(p => p.Images)
                    .FirstOrDefaultAsync(p => p.Id == request.ProductId);

                if (product == null)
                    return NotFound(new { message = "Product not found" });

                var wishlistItem = new WishlistItem
                {
                    WishlistId = wishlist.Id,
                    ProductId = request.ProductId,
                    VariantId = request.VariantId,
                    VariantNameSnapshot = request.VariantName,
                    VariantSkuSnapshot = request.VariantSku,
                    ProductNameSnapshot = product.Name,
                    PriceSnapshot = request.Price,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Repository<WishlistItem>().AddAsync(wishlistItem);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Item added to wishlist",
                    wishlistId = wishlist.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error adding to wishlist", error = ex.Message });
            }
        }

        // DELETE: api/wishlist/remove/{wishlistItemId}
        [HttpDelete("remove/{wishlistItemId}")]
        public async Task<IActionResult> RemoveFromWishlist(int wishlistItemId)
        {
            try
            {
                var wishlistItem = await _wishlistItems.FirstOrDefaultAsync(i => i.Id == wishlistItemId);

                if (wishlistItem == null)
                    return NotFound(new { message = "Wishlist item not found" });

                _unitOfWork.Repository<WishlistItem>().Delete(wishlistItem);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new { success = true, message = "Item removed from wishlist" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error removing from wishlist", error = ex.Message });
            }
        }

        // DELETE: api/wishlist/clear/{customerId}
        [HttpDelete("clear/{customerId}")]
        public async Task<IActionResult> ClearWishlist(string customerId)
        {
            try
            {
                var wishlist = await _wishlists
                    .Include(w => w.Items)
                    .FirstOrDefaultAsync(w => w.CustomerId == customerId);

                if (wishlist != null)
                {
                    foreach (var item in wishlist.Items)
                    {
                        _unitOfWork.Repository<WishlistItem>().Delete(item);
                    }
                    await _unitOfWork.SaveChangesAsync();
                }

                return Ok(new { success = true, message = "Wishlist cleared" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error clearing wishlist", error = ex.Message });
            }
        }

        // POST: api/wishlist/move-to-cart
        [HttpPost("move-to-cart")]
        public async Task<IActionResult> MoveToCart([FromBody] MoveToCartRequest request)
        {
            try
            {
                var wishlistItem = await _wishlistItems
                    .Include(i => i.Product)
                    .FirstOrDefaultAsync(i => i.Id == request.WishlistItemId);

                if (wishlistItem == null)
                    return NotFound(new { message = "Wishlist item not found" });

                // حذف من wishlist
                _unitOfWork.Repository<WishlistItem>().Delete(wishlistItem);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Item moved to cart",
                    product = new
                    {
                        id = wishlistItem.ProductId,
                        name = wishlistItem.ProductNameSnapshot,
                        price = wishlistItem.PriceSnapshot,
                        sku = wishlistItem.VariantSkuSnapshot ?? wishlistItem.Product?.Sku
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error moving to cart", error = ex.Message });
            }
        }
    }

    public class AddToWishlistRequest
    {
        public string CustomerId { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public int? VariantId { get; set; }
        public string? VariantName { get; set; }
        public string? VariantSku { get; set; }
        public decimal Price { get; set; }
    }

    public class MoveToCartRequest
    {
        public int WishlistItemId { get; set; }
        public string CustomerId { get; set; } = string.Empty;
    }
}