using Microsoft.AspNetCore.Mvc;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace DebugOman.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CartController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICouponService _couponService;
        private readonly IQueryable<Cart> _carts;
        private readonly IQueryable<CartItem> _cartItems;

        public CartController(IUnitOfWork unitOfWork, ICouponService couponService)
        {
            _unitOfWork = unitOfWork;
            _couponService = couponService;
            _carts = _unitOfWork.Repository<Cart>().Query();
            _cartItems = _unitOfWork.Repository<CartItem>().Query();
        }

        [HttpGet("{customerId}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> GetCart(string customerId)
        {
            try
            {
                var cart = await _carts
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                            .ThenInclude(p => p.Images)
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId && !c.IsCheckedOut);

                if (cart == null)
                {
                    return Ok(new { items = new List<object>(), total = 0, count = 0, coupon = (object?)null, couponDiscount = 0, discountedTotal = 0 });
                }

                Coupon? appliedCoupon = null;
                decimal couponDiscount = 0;

                if (!string.IsNullOrEmpty(cart.AppliedCouponCode))
                {
                    appliedCoupon = await _couponService.GetByCodeAsync(cart.AppliedCouponCode);
                    if (appliedCoupon != null)
                    {
                        var subtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
                        var validation = await _couponService.ValidateCouponAsync(
                            cart.AppliedCouponCode,
                            subtotal,
                            customerId);

                        if (validation.IsValid)
                        {
                            couponDiscount = validation.DiscountAmount;
                            cart.CouponDiscount = couponDiscount;
                            await _unitOfWork.SaveChangesAsync();
                        }
                        else
                        {
                            cart.AppliedCouponCode = null;
                            cart.AppliedCouponId = null;
                            cart.CouponDiscount = 0;
                            await _unitOfWork.SaveChangesAsync();
                        }
                    }
                }

                var subtotalAmount = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
                var discountedTotal = subtotalAmount - cart.CouponDiscount;

                var cartDto = new
                {
                    id = cart.Id,
                    items = cart.Items.Select(item => new
                    {
                        id = item.Id,
                        productId = item.ProductId,
                        name = item.ProductNameSnapshot,
                        sku = item.VariantSkuSnapshot ?? item.Product?.Sku,
                        price = item.UnitPrice,
                        originalPrice = item.Product?.Price ?? item.UnitPrice,
                        quantity = item.Quantity,
                        imageUrl = item.Product?.Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                            ?? item.Product?.Images?.FirstOrDefault()?.ImageUrl,
                        variantName = item.VariantNameSnapshot,
                        variantId = item.VariantId,
                        inStock = item.Product?.IsInStock() ?? false,
                        hasActiveDiscount = item.Product?.HasActiveDiscount() ?? false,
                        discountPercentage = item.Product?.DiscountPercentage ?? 0,
                        discountedPrice = item.Product?.GetDiscountedPrice() ?? item.UnitPrice
                    }).ToList(),
                    total = subtotalAmount,
                    count = cart.Items.Sum(i => i.Quantity),
                    coupon = appliedCoupon != null ? new
                    {
                        id = appliedCoupon.Id,
                        code = appliedCoupon.Code,
                        name = appliedCoupon.Name,
                        discountType = appliedCoupon.DiscountType.ToString(),
                        discountValue = appliedCoupon.DiscountValue,
                        discountAmount = cart.CouponDiscount
                    } : null,
                    couponDiscount = cart.CouponDiscount,
                    discountedTotal = discountedTotal
                };

                return Ok(cartDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching cart", error = ex.Message });
            }
        }

        // POST: api/cart/apply-coupon/{customerId}
        [HttpPost("apply-coupon/{customerId}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> ApplyCoupon(string customerId, [FromBody] ApplyCouponToCartRequest request)
        {
            try
            {
                var cart = await _carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId && !c.IsCheckedOut);

                if (cart == null)
                {
                    return NotFound(new { message = "Cart not found" });
                }

                var subtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
                var validation = await _couponService.ValidateCouponAsync(request.CouponCode, subtotal, customerId);

                if (!validation.IsValid)
                {
                    return BadRequest(new { message = validation.ErrorMessage });
                }

                cart.AppliedCouponCode = request.CouponCode;
                cart.AppliedCouponId = validation.Coupon?.Id;
                cart.CouponDiscount = validation.DiscountAmount;
                cart.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Cart>().Update(cart);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    discountAmount = validation.DiscountAmount,
                    coupon = new
                    {
                        id = validation.Coupon?.Id,
                        code = validation.Coupon?.Code,
                        name = validation.Coupon?.Name,
                        discountType = validation.Coupon?.DiscountType.ToString(),
                        discountValue = validation.Coupon?.DiscountValue
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error applying coupon", error = ex.Message });
            }
        }

        // DELETE: api/cart/remove-coupon/{customerId}
        [HttpDelete("remove-coupon/{customerId}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> RemoveCoupon(string customerId)
        {
            try
            {
                var cart = await _carts
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId && !c.IsCheckedOut);

                if (cart == null)
                {
                    return NotFound(new { message = "Cart not found" });
                }

                cart.AppliedCouponCode = null;
                cart.AppliedCouponId = null;
                cart.CouponDiscount = 0;
                cart.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<Cart>().Update(cart);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new { success = true, message = "Coupon removed successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error removing coupon", error = ex.Message });
            }
        }
        // POST: api/cart/add
        [HttpPost("add")]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                var cart = await _carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == request.CustomerId && !c.IsCheckedOut);

                if (cart == null)
                {
                    cart = new Cart
                    {
                        CustomerId = request.CustomerId,
                        CreatedAt = DateTime.UtcNow,
                        Items = new List<CartItem>()
                    };
                    await _unitOfWork.Repository<Cart>().AddAsync(cart);
                    await _unitOfWork.SaveChangesAsync();
                }

                var product = await _unitOfWork.Repository<Product>()
                    .Query()
                    .Include(p => p.Images)
                    .FirstOrDefaultAsync(p => p.Id == request.ProductId);

                if (product == null)
                    return NotFound(new { message = "Product not found" });

                var unitPrice = request.UnitPrice > 0 ? request.UnitPrice : product.Price;

                var existingItem = cart.Items.FirstOrDefault(i =>
                    i.ProductId == request.ProductId &&
                    i.VariantId == request.VariantId);

                if (existingItem != null)
                {
                    existingItem.Quantity += request.Quantity;
                    existingItem.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<CartItem>().Update(existingItem);
                }
                else
                {
                    var cartItem = new CartItem
                    {
                        CartId = cart.Id,
                        ProductId = request.ProductId,
                        VariantId = request.VariantId,
                        VariantNameSnapshot = request.VariantName,
                        VariantSkuSnapshot = request.VariantSku,
                        ProductNameSnapshot = product.Name,
                        UnitPrice = unitPrice,
                        Quantity = request.Quantity,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _unitOfWork.Repository<CartItem>().AddAsync(cartItem);
                }

                if (!string.IsNullOrEmpty(cart.AppliedCouponCode))
                {
                    var newSubtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
                    var validation = await _couponService.ValidateCouponAsync(cart.AppliedCouponCode, newSubtotal, request.CustomerId);

                    if (validation.IsValid)
                    {
                        cart.CouponDiscount = validation.DiscountAmount;
                    }
                    else
                    {
                        cart.AppliedCouponCode = null;
                        cart.AppliedCouponId = null;
                        cart.CouponDiscount = 0;
                    }
                    cart.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Cart>().Update(cart);
                }

                await _unitOfWork.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Item added to cart",
                    cartId = cart.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error adding to cart", error = ex.Message });
            }
        }

        // PUT: api/cart/update
        [HttpPut("update")]
        public async Task<IActionResult> UpdateCartItem([FromBody] UpdateCartItemRequest request)
        {
            try
            {
                var cartItem = await _cartItems.FirstOrDefaultAsync(i => i.Id == request.CartItemId);

                if (cartItem == null)
                    return NotFound(new { message = "Cart item not found" });

                cartItem.Quantity = request.Quantity;
                cartItem.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<CartItem>().Update(cartItem);

                var cart = await _carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.Id == cartItem.CartId);

                if (cart != null && !string.IsNullOrEmpty(cart.AppliedCouponCode))
                {
                    var newSubtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
                    var validation = await _couponService.ValidateCouponAsync(cart.AppliedCouponCode, newSubtotal, cart.CustomerId);

                    if (validation.IsValid)
                    {
                        cart.CouponDiscount = validation.DiscountAmount;
                    }
                    else
                    {
                        cart.AppliedCouponCode = null;
                        cart.AppliedCouponId = null;
                        cart.CouponDiscount = 0;
                    }
                    cart.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Cart>().Update(cart);
                }

                await _unitOfWork.SaveChangesAsync();

                return Ok(new { success = true, message = "Cart updated" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating cart", error = ex.Message });
            }
        }

        // DELETE: api/cart/remove/{cartItemId}
        [HttpDelete("remove/{cartItemId}")]
        public async Task<IActionResult> RemoveFromCart(int cartItemId)
        {
            try
            {
                var cartItem = await _cartItems.FirstOrDefaultAsync(i => i.Id == cartItemId);

                if (cartItem == null)
                    return NotFound(new { message = "Cart item not found" });

                var cartId = cartItem.CartId;
                _unitOfWork.Repository<CartItem>().Delete(cartItem);

                var cart = await _carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.Id == cartId);

                if (cart != null && !string.IsNullOrEmpty(cart.AppliedCouponCode))
                {
                    var newSubtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
                    var validation = await _couponService.ValidateCouponAsync(cart.AppliedCouponCode, newSubtotal, cart.CustomerId);

                    if (validation.IsValid && newSubtotal > 0)
                    {
                        cart.CouponDiscount = validation.DiscountAmount;
                    }
                    else
                    {
                        cart.AppliedCouponCode = null;
                        cart.AppliedCouponId = null;
                        cart.CouponDiscount = 0;
                    }
                    cart.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Cart>().Update(cart);
                }

                await _unitOfWork.SaveChangesAsync();

                return Ok(new { success = true, message = "Item removed from cart" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error removing from cart", error = ex.Message });
            }
        }

        // DELETE: api/cart/clear/{customerId}
        [HttpDelete("clear/{customerId}")]
        public async Task<IActionResult> ClearCart(string customerId)
        {
            try
            {
                var cart = await _carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId && !c.IsCheckedOut);

                if (cart != null)
                {
                    foreach (var item in cart.Items)
                    {
                        _unitOfWork.Repository<CartItem>().Delete(item);
                    }
  
                    await _unitOfWork.SaveChangesAsync();
                }

                return Ok(new { success = true, message = "Cart cleared" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error clearing cart", error = ex.Message });
            }
        }
    }

    public class AddToCartRequest
    {
        public string CustomerId { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public int? VariantId { get; set; }
        public string? VariantName { get; set; }
        public string? VariantSku { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }

    public class UpdateCartItemRequest
    {
        public int CartItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class ApplyCouponToCartRequest
    {
        public string CouponCode { get; set; } = string.Empty;
    }
}