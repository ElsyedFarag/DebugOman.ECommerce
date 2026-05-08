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
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly ILogger<OrderController> _logger;

        public OrderController(ApplicationDbContext dbContext, ILogger<OrderController> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        [HttpPost("create-from-cart")]
        public async Task<IActionResult> CreateOrderFromCart([FromBody] CreateOrderFromCartRequest request)
        {
            try
            {
                _logger.LogInformation("CreateOrderFromCart called");

                if (request == null)
                    return BadRequest(new { error = "Request body cannot be empty" });

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Inventories)
                    .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

                if (cart == null)
                    return NotFound(new { error = "No active cart found. Please add items to your cart first." });

                if (cart.Items == null || !cart.Items.Any())
                    return BadRequest(new { error = "Cart is empty. Please add items to your cart." });

                using var transaction = await _dbContext.Database.BeginTransactionAsync();

                try
                {
                    decimal subTotal = 0, totalDiscount = 0;

                    foreach (var item in cart.Items)
                    {
                        var discountedPrice = (item.Product != null && item.Product.GetDiscountedPrice() > 0 && item.Product.GetDiscountedPrice() < item.Product.Price)
                            ? item.Product.GetDiscountedPrice()
                            : item.UnitPrice;

                        var itemTotal = discountedPrice * item.Quantity;
                        var originalTotal = item.UnitPrice * item.Quantity;
                        subTotal += itemTotal;
                        totalDiscount += originalTotal - itemTotal;
                    }

                    var order = new Order
                    {
                        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                        Source = OrderSource.Online,
                        CustomerName = request.CustomerName ?? cart.Items.FirstOrDefault()?.ProductNameSnapshot,
                        CustomerEmail = request.CustomerEmail,
                        CustomerPhone = request.CustomerPhone,
                        ShippingAddress = request.ShippingAddress,
                        ShippingCity = request.ShippingCity,
                        ShippingState = request.ShippingState,
                        ShippingZipCode = request.ShippingZipCode,
                        Status = OrderStatus.Pending,
                        OrderDate = DateTime.UtcNow,
                        SubTotal = subTotal,
                        Discount = totalDiscount,
                        PaymentMethod = request.PaymentMethod,
                        Tax = 0,
                        ShippingCost = 0,
                        TotalAmount = subTotal - totalDiscount,
                        PaymentStatus = PaymentStatus.Pending,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _dbContext.Orders.AddAsync(order);
                    await _dbContext.SaveChangesAsync();

                    foreach (var cartItem in cart.Items)
                    {
                        var discountedPrice = (cartItem.Product != null && cartItem.Product.GetDiscountedPrice() > 0 && cartItem.Product.GetDiscountedPrice() < cartItem.Product.Price)
                            ? cartItem.Product.GetDiscountedPrice()
                            : cartItem.UnitPrice;

                        var orderLine = new OrderLine
                        {
                            OrderId = order.Id,
                            ProductId = cartItem.ProductId,
                            ProductNameSnapshot = cartItem.ProductNameSnapshot,
                            Quantity = cartItem.Quantity,
                            UnitPrice = discountedPrice,
                            TotalPrice = discountedPrice * cartItem.Quantity
                        };
                        await _dbContext.OrderLines.AddAsync(orderLine);

                        var inventory = cartItem.Product?.Inventories?.FirstOrDefault();
                        if (inventory != null)
                        {
                            inventory.Quantity -= cartItem.Quantity;
                            inventory.SoldQuantity += cartItem.Quantity;
                            inventory.UpdateStockStatus();
                        }
                    }

                    var invoice = new Invoice
                    {
                        OrderId = order.Id,
                        InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}",
                        InvoiceDate = DateTime.UtcNow,
                        DueDate = DateTime.UtcNow.AddDays(7),
                        TotalAmount = order.TotalAmount,
                        SubTotal = order.SubTotal,
                        Discount = order.Discount,
                        Status = InvoiceStatus.Draft,
                        PaymentStatus = PaymentStatus.Pending,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _dbContext.Invoices.AddAsync(invoice);

                    cart.IsCheckedOut = true;
                    cart.UpdatedAt = DateTime.UtcNow;

                    await _dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Ok(new
                    {
                        success = true,
                        orderId = order.Id,
                        orderNumber = order.OrderNumber,
                        totalAmount = order.TotalAmount,
                        message = "Order created successfully"
                    });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error in transaction");
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order from cart");
                return StatusCode(500, new { error = "Failed to create order", details = ex.Message });
            }
        }
    }

    public class CreateOrderFromCartRequest
    {
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public string? ShippingAddress { get; set; }
        public string? ShippingCity { get; set; }
        public string? ShippingState { get; set; }
        public string? ShippingZipCode { get; set; }
        public string? Notes { get; set; }
        public string? PaymentMethod { get; set; }
    }
}