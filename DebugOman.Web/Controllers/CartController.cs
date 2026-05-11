using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Threading.Tasks;
using DebugOman.Domain.Enums;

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

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetUserCart()
        {
            try
            {
                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                _logger.LogInformation("Getting cart for user: {CustomerId}", CustomerId);

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventories)
                    .FirstOrDefaultAsync(c => c.CustomerId == CustomerId && !c.IsCheckedOut);

                if (cart == null)
                {
                    return Ok(new { items = new List<CartItemResponseDto>(), total = 0m, itemCount = 0 });
                }

                var cartItems = new List<CartItemResponseDto>();
                foreach (var item in cart.Items)
                {
                    var product = item.Product;
                    var currentPrice = item.UnitPrice;
                    var hasDiscount = product?.HasActiveDiscount() ?? false;

                    cartItems.Add(new CartItemResponseDto
                    {
                        Id = item.ProductId,
                        Name = item.ProductNameSnapshot,
                        Price = currentPrice,
                        Quantity = item.Quantity,
                        ImageUrl = product?.GetPrimaryImageUrl(),
                        Stock = item.VariantId > 0
                            ? product?.Variants?.FirstOrDefault(v => v.Id == item.VariantId)?.Quantity ?? 0
                            : product?.GetTotalAvailableStock() ?? 0,
                        HasDiscount = hasDiscount,
                        DiscountedPrice = currentPrice,
                        DiscountPercentage = product?.DiscountPercentage ?? 0,
                        VariantId = item.VariantId,
                        VariantName = item.VariantNameSnapshot,
                        VariantSku = item.VariantSkuSnapshot
                    });
                }

                var total = cartItems.Sum(i => i.Price * i.Quantity);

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
                _logger.LogError(ex, "Error getting cart for user: {CustomerId}", GetCustomerId());
                return StatusCode(500, new { error = "Failed to get cart", details = ex.Message });
            }
        }

        [HttpPost("add")]
        [Authorize]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                _logger.LogInformation("AddToCart called with ProductId: {ProductId}, VariantId: {VariantId}, Quantity: {Quantity}",
                    request?.ProductId, request?.VariantId, request?.Quantity);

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

                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var product = await _dbContext.Products
                    .Include(p => p.Inventories)
                    .Include(p => p.Variants)
                    .FirstOrDefaultAsync(p => p.Id == request.ProductId);

                if (product == null)
                {
                    return NotFound(new { error = "Product not found" });
                }

                if (!product.IsActive || !product.IsPublished)
                {
                    return BadRequest(new { error = "Product is not available" });
                }

                ProductVariant? selectedVariant = null;
                decimal finalPrice;
                string variantName = "";
                string variantSku = "";
                int availableStock;

                if (request.VariantId.HasValue && request.VariantId.Value > 0)
                {
                    selectedVariant = product.Variants?.FirstOrDefault(v => v.Id == request.VariantId.Value);
                    if (selectedVariant == null)
                    {
                        return BadRequest(new { error = "Selected variant not found" });
                    }

                    finalPrice = product.Price + selectedVariant.PriceAdjustment;

                    if (product.HasActiveDiscount())
                    {
                        finalPrice = finalPrice - (finalPrice * product.DiscountPercentage / 100);
                    }

                    variantName = selectedVariant.VariantName ?? "";
                    variantSku = selectedVariant.Sku ?? "";
                    availableStock = selectedVariant.Quantity;
                }
                else
                {
                    finalPrice = product.GetDiscountedPrice();
                    availableStock = product.GetTotalAvailableStock();
                }

                if (availableStock < request.Quantity && !product.AllowBackOrder)
                {
                    return BadRequest(new
                    {
                        error = $"Only {availableStock} items available in stock",
                        availableStock
                    });
                }

                var cart = await GetOrCreateCart(CustomerId.Value);

                var existingItem = cart.Items.FirstOrDefault(i =>
                i.ProductId == request.ProductId &&
                i.VariantId == (request.VariantId ?? 0));

                if (existingItem != null)
                {
                    var newQuantity = existingItem.Quantity + request.Quantity;
                    if (!product.AllowBackOrder && newQuantity > availableStock)
                    {
                        return BadRequest(new
                        {
                            error = $"Cannot add more than {availableStock} items for this variant",
                            availableStock
                        });
                    }
                    existingItem.Quantity = newQuantity;
                    existingItem.UnitPrice = finalPrice; 
                    existingItem.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    cart.Items.Add(new CartItem
                    {
                        ProductId = request.ProductId,
                        ProductNameSnapshot = product.Name,
                        UnitPrice = finalPrice,
                        Quantity = request.Quantity,
                        CreatedAt = DateTime.UtcNow,
                        VariantId = request.VariantId ?? 0,
                        VariantNameSnapshot = variantName,
                        VariantSkuSnapshot = variantSku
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
                _logger.LogError(ex, "Error adding to cart for user: {CustomerId}", GetCustomerId());
                return StatusCode(500, new { error = "Failed to add to cart", details = ex.Message });
            }
        }

        [HttpPut("update")]
        [Authorize]
        public async Task<IActionResult> UpdateCartItem([FromBody] UpdateCartItemRequest request)
        {
            try
            {
                _logger.LogInformation("UpdateCartItem called with ProductId: {ProductId}, VariantId: {VariantId}, Quantity: {Quantity}",
                    request?.ProductId, request?.VariantId, request?.Quantity);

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

                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await GetOrCreateCart(CustomerId.Value);
                var item = cart.Items.FirstOrDefault(i =>
                    i.ProductId == request.ProductId &&
                    i.VariantId == (request.VariantId ?? 0));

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
                    var product = await _dbContext.Products
                        .Include(p => p.Variants)
                        .FirstOrDefaultAsync(p => p.Id == request.ProductId);

                    int availableStock;
                    if (request.VariantId.HasValue && request.VariantId.Value > 0)
                    {
                        var variant = product?.Variants?.FirstOrDefault(v => v.Id == request.VariantId.Value);
                        availableStock = variant?.Quantity ?? 0;
                    }
                    else
                    {
                        availableStock = product?.GetTotalAvailableStock() ?? 0;
                    }

                    if (request.Quantity > availableStock && (product == null || !product.AllowBackOrder))
                    {
                        return BadRequest(new
                        {
                            error = $"Only {availableStock} items available",
                            availableStock
                        });
                    }

                    item.Quantity = request.Quantity;
                    item.UpdatedAt = DateTime.UtcNow;
                }

                await _dbContext.SaveChangesAsync();

                var updatedCart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventories)
                    .FirstOrDefaultAsync(c => c.Id == cart.Id);

                var cartItems = new List<CartItemResponseDto>();
                foreach (var item2 in updatedCart.Items)
                {
                    var product = item2.Product;
                    var currentPrice = item2.UnitPrice;

                    cartItems.Add(new CartItemResponseDto
                    {
                        Id = item2.ProductId,
                        Name = item2.ProductNameSnapshot,
                        Price = currentPrice,
                        Quantity = item2.Quantity,
                        ImageUrl = product?.GetPrimaryImageUrl(),
                        Stock = item2.VariantId > 0
                            ? product?.Variants?.FirstOrDefault(v => v.Id == item2.VariantId)?.Quantity ?? 0
                            : product?.GetTotalAvailableStock() ?? 0,
                        HasDiscount = product?.HasActiveDiscount() ?? false,
                        DiscountedPrice = currentPrice,
                        DiscountPercentage = product?.DiscountPercentage ?? 0,
                        VariantId = item2.VariantId,
                        VariantName = item2.VariantNameSnapshot,
                        VariantSku = item2.VariantSkuSnapshot
                    });
                }

                var total = cartItems.Sum(i => i.Price * i.Quantity);

                return Ok(new { success = true, items = cartItems, total });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cart for user: {CustomerId}", GetCustomerId());
                return StatusCode(500, new { error = "Failed to update cart", details = ex.Message });
            }
        }

        [HttpDelete("remove/{productId}")]
        [Authorize]
        public async Task<IActionResult> RemoveFromCart(int productId, [FromQuery] int? variantId = null)
        {
            try
            {
                _logger.LogInformation("RemoveFromCart called with ProductId: {ProductId}, VariantId: {VariantId}", productId, variantId);

                if (productId <= 0)
                {
                    return BadRequest(new { error = "Invalid product ID" });
                }

                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await GetOrCreateCart(CustomerId.Value);
                var item = cart.Items.FirstOrDefault(i =>
                    i.ProductId == productId &&
                    i.VariantId == (variantId ?? 0));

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
                _logger.LogError(ex, "Error removing from cart for user: {CustomerId}", GetCustomerId());
                return StatusCode(500, new { error = "Failed to remove from cart", details = ex.Message });
            }
        }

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

                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await GetOrCreateCart(CustomerId.Value);

                foreach (var localItem in request.Items)
                {
                    var product = await _dbContext.Products
                        .Include(p => p.Variants)
                        .FirstOrDefaultAsync(p => p.Id == localItem.Id);

                    if (product == null || !product.IsActive || !product.IsPublished)
                        continue;

                    decimal finalPrice;
                    string variantName = "";
                    string variantSku = "";

                    if (localItem.VariantId.HasValue && localItem.VariantId.Value > 0)
                    {
                        var variant = product.Variants?.FirstOrDefault(v => v.Id == localItem.VariantId.Value);
                        if (variant != null)
                        {
                            finalPrice = product.Price + variant.PriceAdjustment;
                            if (product.HasActiveDiscount())
                            {
                                finalPrice = finalPrice - (finalPrice * product.DiscountPercentage / 100);
                            }
                            variantName = variant.VariantName ?? "";
                            variantSku = variant.Sku ?? "";
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else
                    {
                        finalPrice = product.GetDiscountedPrice();
                    }

                    var existingItem = cart.Items.FirstOrDefault(i =>
                        i.ProductId == localItem.Id &&
                        i.VariantId == (localItem.VariantId ?? 0));

                    if (existingItem != null)
                    {
                        existingItem.Quantity = localItem.Quantity;
                        existingItem.UnitPrice = finalPrice;
                        existingItem.UpdatedAt = DateTime.UtcNow;
                    }
                    else if (localItem.Quantity > 0)
                    {
                        cart.Items.Add(new CartItem
                        {
                            ProductId = localItem.Id,
                            ProductNameSnapshot = product.Name,
                            UnitPrice = finalPrice,
                            Quantity = localItem.Quantity,
                            CreatedAt = DateTime.UtcNow,
                            VariantId = localItem.VariantId ?? 0,
                            VariantNameSnapshot = variantName,
                            VariantSkuSnapshot = variantSku
                        });
                    }
                }

                await _dbContext.SaveChangesAsync();

                var updatedCart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventories)
                    .FirstOrDefaultAsync(c => c.Id == cart.Id);

                var cartItems = new List<CartItemResponseDto>();
                foreach (var item in updatedCart.Items)
                {
                    var product = item.Product;
                    var currentPrice = item.UnitPrice;

                    cartItems.Add(new CartItemResponseDto
                    {
                        Id = item.ProductId,
                        Name = item.ProductNameSnapshot,
                        Price = currentPrice,
                        Quantity = item.Quantity,
                        ImageUrl = product?.GetPrimaryImageUrl(),
                        Stock = item.VariantId > 0
                            ? product?.Variants?.FirstOrDefault(v => v.Id == item.VariantId)?.Quantity ?? 0
                            : product?.GetTotalAvailableStock() ?? 0,
                        HasDiscount = product?.HasActiveDiscount() ?? false,
                        DiscountedPrice = currentPrice,
                        DiscountPercentage = product?.DiscountPercentage ?? 0,
                        VariantId = item.VariantId,
                        VariantName = item.VariantNameSnapshot,
                        VariantSku = item.VariantSkuSnapshot
                    });
                }

                var total = cartItems.Sum(i => i.Price * i.Quantity);

                return Ok(new { items = cartItems, total });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing cart for user: {CustomerId}", GetCustomerId());
                return StatusCode(500, new { error = "Failed to sync cart", details = ex.Message });
            }
        }

        [HttpDelete("clear")]
        [Authorize]
        public async Task<IActionResult> ClearCart()
        {
            try
            {
                _logger.LogInformation("ClearCart called");

                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Unauthorized(new { error = "User not authenticated" });
                }

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == CustomerId && !c.IsCheckedOut);

                if (cart != null)
                {
                    cart.Items.Clear();
                    await _dbContext.SaveChangesAsync();
                }

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cart for user: {CustomerId}", GetCustomerId());
                return StatusCode(500, new { error = "Failed to clear cart", details = ex.Message });
            }
        }

        [HttpGet("count")]
        [Authorize]
        public async Task<IActionResult> GetCartCount()
        {
            try
            {
                var CustomerId = await GetCustomerId();
                if (!CustomerId.HasValue)
                {
                    return Ok(new { count = 0 });
                }

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == CustomerId && !c.IsCheckedOut);

                var count = cart?.Items.Sum(i => i.Quantity) ?? 0;

                return Ok(new { count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cart count");
                return Ok(new { count = 0 });
            }
        }


        [HttpPost("clear-after-payment")]
        [Authorize]
        public async Task<IActionResult> ClearCartAfterPayment([FromBody] ClearCartAfterPaymentRequest request)
        {
            try
            {
                _logger.LogInformation("ClearCartAfterPayment called for OrderId: {OrderId}", request?.OrderId);

                if (request == null || request.OrderId <= 0)
                    return BadRequest(new { error = "Invalid order ID" });

                var customerId = await GetCustomerId();
                if (!customerId.HasValue)
                    return Unauthorized(new { error = "User not authenticated" });

                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.CustomerId == customerId);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                if (order.PaymentStatus != PaymentStatus.Paid)
                    return BadRequest(new { error = "Order has not been paid yet" });

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId && !c.IsCheckedOut);

                if (cart != null)
                {
                    cart.Items.Clear();
                    cart.IsCheckedOut = true;
                    cart.UpdatedAt = DateTime.UtcNow;
                    await _dbContext.SaveChangesAsync();

                    _logger.LogInformation("Cart cleared after successful payment for UserId: {UserId}, OrderId: {OrderId}", customerId, request.OrderId);
                }

                return Ok(new { success = true, message = "Cart cleared successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cart after payment");
                return StatusCode(500, new { error = "Failed to clear cart", details = ex.Message });
            }
        }

       
        #region Private Methods

        private async Task<int?> GetCustomerId()
        {
            var UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(UserId))
            {
                UserId = User.FindFirst("sub")?.Value;
            }

            if (string.IsNullOrEmpty(UserId))
            {
                UserId = User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
            }

            var customer = await _dbContext.Customers.FirstOrDefaultAsync(c => c.IdentityUserId == UserId);
            if (customer == null)
                return null;

            _logger.LogInformation("Extracted CustomerId: {CustomerId}", customer.Id);
            return customer.Id;
        }

        private async Task<Cart> GetOrCreateCart(int CustomerId)
        {
            var cart = await _dbContext.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.CustomerId == CustomerId && !c.IsCheckedOut);

            if (cart == null)
            {
                _logger.LogInformation("Creating new cart for user: {CustomerId}", CustomerId);
                cart = new Cart
                {
                    CustomerId = CustomerId,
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

    public class ClearCartAfterPaymentRequest
    {
        public int OrderId { get; set; }
    }
    public class AddToCartRequest
    {
        public int ProductId { get; set; }
        public int? VariantId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemRequest
    {
        public int ProductId { get; set; }
        public int? VariantId { get; set; }
        public int Quantity { get; set; }
    }

    public class SyncCartRequest
    {
        public List<CartItemSyncDto> Items { get; set; } = new();
    }

    public class CartItemSyncDto
    {
        public int Id { get; set; }
        public int? VariantId { get; set; }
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
        public int? VariantId { get; set; }
        public string? VariantName { get; set; }
        public string? VariantSku { get; set; }
    }
}