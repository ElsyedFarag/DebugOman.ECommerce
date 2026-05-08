// DebugOman.Web/Controllers/CartController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace DebugOman.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CartController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly ILogger<CartController> _logger;

        public CartController(ApplicationDbContext dbContext, ILogger<CartController> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        // جلب سلة المستخدم
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetUserCart()
        {
            try
            {
                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                _logger.LogInformation("Getting cart for user: {UserId}", userId);

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventories)
                    .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

                if (cart == null)
                {
                    return Ok(new { items = new List<CartItemResponseDto>(), total = 0m, itemCount = 0 });
                }

                var cartItems = new List<CartItemResponseDto>();
                foreach (var item in cart.Items)
                {
                    var product = item.Product;
                    var discountedPrice = product?.GetDiscountedPrice() ?? item.UnitPrice;
                    var hasDiscount = product?.HasActiveDiscount() ?? false;

                    cartItems.Add(new CartItemResponseDto
                    {
                        Id = item.ProductId,
                        Name = item.ProductNameSnapshot,
                        Price = item.UnitPrice,
                        Quantity = item.Quantity,
                        ImageUrl = product?.GetPrimaryImageUrl(),
                        Stock = product?.GetTotalAvailableStock() ?? 0,
                        HasDiscount = hasDiscount,
                        DiscountedPrice = discountedPrice,
                        DiscountPercentage = product?.DiscountPercentage ?? 0
                    });
                }

                var total = cartItems.Sum(i =>
                    (i.HasDiscount && i.DiscountedPrice < i.Price ? i.DiscountedPrice : i.Price) * i.Quantity);

                return Ok(new
                {
                    items = cartItems,
                    total,
                    itemCount = cartItems.Sum(i => i.Quantity),
                    cartId = cart.Id
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cart for user: {UserId}", GetUserId());
                return StatusCode(500, new { error = "Failed to get cart", details = ex.Message });
            }
        }

        // إضافة منتج إلى السلة
        [HttpPost("add")]
        [Authorize]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                _logger.LogInformation("AddToCart called with ProductId: {ProductId}, Quantity: {Quantity}",
                    request?.ProductId, request?.Quantity);

                if (request == null)
                {
                    return BadRequest(new { error = "Request body is required" });
                }

                if (request.ProductId <= 0)
                {
                    return BadRequest(new { error = "Invalid product ID" });
                }

                if (request.Quantity <= 0)
                {
                    return BadRequest(new { error = "Quantity must be greater than 0" });
                }

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var product = await _dbContext.Products
                    .Include(p => p.Inventories)
                    .FirstOrDefaultAsync(p => p.Id == request.ProductId);

                if (product == null)
                {
                    return NotFound(new { error = "Product not found" });
                }

                if (!product.IsActive || !product.IsPublished)
                {
                    return BadRequest(new { error = "Product is not available" });
                }

                var availableStock = product.GetTotalAvailableStock();
                if (availableStock < request.Quantity && !product.AllowBackOrder)
                {
                    return BadRequest(new
                    {
                        error = $"Only {availableStock} items available in stock",
                        availableStock
                    });
                }

                var cart = await GetOrCreateCart(userId);
                var discountedPrice = product.GetDiscountedPrice();

                var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId);

                if (existingItem != null)
                {
                    var newQuantity = existingItem.Quantity + request.Quantity;
                    if (!product.AllowBackOrder && newQuantity > availableStock)
                    {
                        return BadRequest(new
                        {
                            error = $"Cannot add more than {availableStock} items",
                            availableStock
                        });
                    }
                    existingItem.Quantity = newQuantity;
                    existingItem.UnitPrice = discountedPrice;
                    existingItem.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    cart.Items.Add(new CartItem
                    {
                        ProductId = request.ProductId,
                        ProductNameSnapshot = product.Name,
                        UnitPrice = discountedPrice,
                        Quantity = request.Quantity,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _dbContext.SaveChangesAsync();

                var cartItemCount = cart.Items.Sum(i => i.Quantity);

                return Ok(new
                {
                    success = true,
                    message = "Product added to cart",
                    cartItemCount = cartItemCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding to cart for user: {UserId}", GetUserId());
                return StatusCode(500, new { error = "Failed to add to cart", details = ex.Message });
            }
        }

        // تحديث كمية منتج في السلة
        [HttpPut("update")]
        [Authorize]
        public async Task<IActionResult> UpdateCartItem([FromBody] UpdateCartItemRequest request)
        {
            try
            {
                _logger.LogInformation("UpdateCartItem called with ProductId: {ProductId}, Quantity: {Quantity}",
                    request?.ProductId, request?.Quantity);

                if (request == null)
                {
                    return BadRequest(new { error = "Request body is required" });
                }

                if (request.ProductId <= 0)
                {
                    return BadRequest(new { error = "Invalid product ID" });
                }

                if (request.Quantity < 0)
                {
                    return BadRequest(new { error = "Quantity cannot be negative" });
                }

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var product = await _dbContext.Products
                    .Include(p => p.Inventories)
                    .FirstOrDefaultAsync(p => p.Id == request.ProductId);

                if (product == null)
                {
                    return NotFound(new { error = "Product not found" });
                }

                var availableStock = product.GetTotalAvailableStock();

                if (request.Quantity > availableStock && !product.AllowBackOrder)
                {
                    return BadRequest(new
                    {
                        error = $"Only {availableStock} items available",
                        availableStock
                    });
                }

                var cart = await GetOrCreateCart(userId);
                var item = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId);

                if (item == null)
                {
                    return NotFound(new { error = "Item not found in cart" });
                }

                if (request.Quantity <= 0)
                {
                    cart.Items.Remove(item);
                }
                else
                {
                    item.Quantity = request.Quantity;
                    item.UnitPrice = product.GetDiscountedPrice();
                    item.UpdatedAt = DateTime.UtcNow;
                }

                await _dbContext.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cart for user: {UserId}", GetUserId());
                return StatusCode(500, new { error = "Failed to update cart", details = ex.Message });
            }
        }

        // حذف منتج من السلة
        [HttpDelete("remove/{productId}")]
        [Authorize]
        public async Task<IActionResult> RemoveFromCart(int productId)
        {
            try
            {
                _logger.LogInformation("RemoveFromCart called with ProductId: {ProductId}", productId);

                if (productId <= 0)
                {
                    return BadRequest(new { error = "Invalid product ID" });
                }

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await GetOrCreateCart(userId);
                var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);

                if (item == null)
                {
                    return NotFound(new { error = "Item not found in cart" });
                }

                cart.Items.Remove(item);
                await _dbContext.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing from cart for user: {UserId}", GetUserId());
                return StatusCode(500, new { error = "Failed to remove from cart", details = ex.Message });
            }
        }

        // مزامنة السلة المحلية مع الخادم
        [HttpPost("sync")]
        [Authorize]
        public async Task<IActionResult> SyncCart([FromBody] SyncCartRequest request)
        {
            try
            {
                _logger.LogInformation("SyncCart called with {ItemCount} items", request?.Items?.Count ?? 0);

                if (request == null)
                {
                    return BadRequest(new { error = "Request body is required" });
                }

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await GetOrCreateCart(userId);

                foreach (var localItem in request.Items)
                {
                    var product = await _dbContext.Products
                        .FirstOrDefaultAsync(p => p.Id == localItem.Id);

                    if (product == null || !product.IsActive || !product.IsPublished)
                        continue;

                    var discountedPrice = product.GetDiscountedPrice();
                    var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == localItem.Id);

                    if (existingItem != null)
                    {
                        existingItem.Quantity = localItem.Quantity;
                        existingItem.UnitPrice = discountedPrice;
                        existingItem.UpdatedAt = DateTime.UtcNow;
                    }
                    else if (localItem.Quantity > 0)
                    {
                        cart.Items.Add(new CartItem
                        {
                            ProductId = localItem.Id,
                            ProductNameSnapshot = product.Name,
                            UnitPrice = discountedPrice,
                            Quantity = localItem.Quantity,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }

                await _dbContext.SaveChangesAsync();

                // إرجاع السلة المحدثة
                var updatedCart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventories)
                    .FirstOrDefaultAsync(c => c.Id == cart.Id);

                var cartItems = new List<CartItemResponseDto>();
                foreach (var item in updatedCart.Items)
                {
                    var product = item.Product;
                    var discountedPrice = product?.GetDiscountedPrice() ?? item.UnitPrice;
                    var hasDiscount = product?.HasActiveDiscount() ?? false;

                    cartItems.Add(new CartItemResponseDto
                    {
                        Id = item.ProductId,
                        Name = item.ProductNameSnapshot,
                        Price = item.UnitPrice,
                        Quantity = item.Quantity,
                        ImageUrl = product?.GetPrimaryImageUrl(),
                        Stock = product?.GetTotalAvailableStock() ?? 0,
                        HasDiscount = hasDiscount,
                        DiscountedPrice = discountedPrice,
                        DiscountPercentage = product?.DiscountPercentage ?? 0
                    });
                }

                var total = cartItems.Sum(i =>
                    (i.HasDiscount && i.DiscountedPrice < i.Price ? i.DiscountedPrice : i.Price) * i.Quantity);

                return Ok(new { items = cartItems, total });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing cart for user: {UserId}", GetUserId());
                return StatusCode(500, new { error = "Failed to sync cart", details = ex.Message });
            }
        }

        // مسح السلة بالكامل
        [HttpDelete("clear")]
        [Authorize]
        public async Task<IActionResult> ClearCart()
        {
            try
            {
                _logger.LogInformation("ClearCart called");

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

                if (cart != null)
                {
                    cart.Items.Clear();
                    await _dbContext.SaveChangesAsync();
                }

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cart for user: {UserId}", GetUserId());
                return StatusCode(500, new { error = "Failed to clear cart", details = ex.Message });
            }
        }

        // الحصول على عدد المنتجات في السلة
        [HttpGet("count")]
        [Authorize]
        public async Task<IActionResult> GetCartCount()
        {
            try
            {
                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Ok(new { count = 0 });
                }

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

                var count = cart?.Items.Sum(i => i.Quantity) ?? 0;

                return Ok(new { count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cart count");
                return Ok(new { count = 0 });
            }
        }

        #region Private Methods

        private string? GetUserId()
        {
            // محاولة الحصول على UserId من ClaimTypes.NameIdentifier
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // إذا لم يوجد، جرب "sub"
            if (string.IsNullOrEmpty(userId))
            {
                userId = User.FindFirst("sub")?.Value;
            }

            // إذا لم يوجد، جرب "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
            if (string.IsNullOrEmpty(userId))
            {
                userId = User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
            }

            _logger.LogInformation("Extracted UserId: {UserId}", userId);
            return userId;
        }

        private async Task<Cart> GetOrCreateCart(string userId)
        {
            var cart = await _dbContext.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

            if (cart == null)
            {
                _logger.LogInformation("Creating new cart for user: {UserId}", userId);
                cart = new Cart
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow,
                    Items = new List<CartItem>()
                };
                await _dbContext.Carts.AddAsync(cart);
                await _dbContext.SaveChangesAsync();
            }

            return cart;
        }

        #endregion
    }

    // DTOs
    public class AddToCartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class SyncCartRequest
    {
        public List<CartItemSyncDto> Items { get; set; } = new();
    }

    public class CartItemSyncDto
    {
        public int Id { get; set; }
        public int Quantity { get; set; }
    }

    public class CartItemResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string? ImageUrl { get; set; }
        public int Stock { get; set; }
        public bool HasDiscount { get; set; }
        public decimal DiscountedPrice { get; set; }
        public decimal DiscountPercentage { get; set; }
    }
}