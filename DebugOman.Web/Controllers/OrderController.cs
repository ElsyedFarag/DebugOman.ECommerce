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

                var customer = await _dbContext.Customers.FirstOrDefaultAsync(c=>c.IdentityUserId == userId);

                if (customer == null)
                    return Unauthorized(new { error = "Customer not found" });

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Inventories)
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Variants)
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
                        var itemTotal = item.UnitPrice * item.Quantity;
                        subTotal += itemTotal;
                    }
                    decimal shippingCost = request.ShippingCost ?? 0;
                    string shippingMethod = request.ShippingMethod ?? "standard";

                    var order = new Order
                    {
                        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                        Source = OrderSource.Online,
                        CustomerId = customer.Id,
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
                        Notes = request.Notes,
                        PaymentMethod = request.PaymentMethod,
                        ShippingCost = shippingCost,
                        ShippingMethod = shippingMethod,
                        Tax = 0,
                        TotalAmount = (subTotal - totalDiscount) + shippingCost,
                        PaymentStatus = PaymentStatus.Pending,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _dbContext.Orders.AddAsync(order);
                    await _dbContext.SaveChangesAsync();

                    foreach (var cartItem in cart.Items)
                    {
                        var unitPrice = cartItem.UnitPrice;
                        var totalPrice = unitPrice * cartItem.Quantity;

                        var orderLine = new OrderLine
                        {
                            OrderId = order.Id,
                            ProductId = cartItem.ProductId,
                            ProductNameSnapshot = cartItem.ProductNameSnapshot,
                            Quantity = cartItem.Quantity,
                            UnitPrice = unitPrice,
                            TotalPrice = totalPrice,
                            VariantId = cartItem.VariantId,
                            VariantNameSnapshot = cartItem.VariantNameSnapshot,
                            VariantSkuSnapshot = cartItem.VariantSkuSnapshot
                        };
                        await _dbContext.OrderLines.AddAsync(orderLine);

                        if (cartItem.VariantId > 0)
                        {
                            var variant = await _dbContext.ProductVariants
                                .FirstOrDefaultAsync(v => v.Id == cartItem.VariantId);
                            if (variant != null)
                            {
                                variant.Quantity -= cartItem.Quantity;
                                variant.UpdatedAt = DateTime.UtcNow;
                            }
                        }
                        else
                        {
                            var inventory = cartItem.Product?.Inventories?.FirstOrDefault();
                            if (inventory != null)
                            {
                                inventory.Quantity -= cartItem.Quantity;
                                inventory.SoldQuantity += cartItem.Quantity;
                                inventory.UpdateStockStatus();
                            }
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


        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var customer = await _dbContext.Customers
                    .FirstOrDefaultAsync(c => c.IdentityUserId == userId);

                if (customer == null)
                    return Unauthorized(new { error = "Customer not found" });

                var order = await _dbContext.Orders
                    .Include(o => o.OrderLines)
                    .Include(o => o.Invoices)
                    .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customer.Id);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = order.Id,
                        orderNumber = order.OrderNumber,
                        status = order.Status.ToString(),
                        paymentStatus = order.PaymentStatus.ToString(),
                        totalAmount = order.TotalAmount,
                        subtotal = order.SubTotal,
                        shippingCost = order.ShippingCost,
                        shippingMethod = order.ShippingMethod,
                        tax = order.Tax,
                        discount = order.Discount,
                        customerName = order.CustomerName,
                        customerEmail = order.CustomerEmail,
                        customerPhone = order.CustomerPhone,
                        shippingAddress = order.ShippingAddress,
                        shippingCity = order.ShippingCity,
                        shippingState = order.ShippingState,
                        shippingZipCode = order.ShippingZipCode,
                        notes = order.Notes,
                        createdAt = order.CreatedAt,
                        orderDate = order.OrderDate,
                        items = order.OrderLines.Select(ol => new
                        {
                            productId = ol.ProductId,
                            productName = ol.ProductNameSnapshot,
                            variantName = ol.VariantNameSnapshot,
                            quantity = ol.Quantity,
                            unitPrice = ol.UnitPrice,
                            totalPrice = ol.TotalPrice
                        })
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order by id");
                return StatusCode(500, new { error = "Failed to get order", details = ex.Message });
            }
        }

        [HttpGet("{id}/status")]
        public async Task<IActionResult> GetOrderStatus(int id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var customer = await _dbContext.Customers
                    .FirstOrDefaultAsync(c => c.IdentityUserId == userId);

                if (customer == null)
                    return Unauthorized(new { error = "Customer not found" });

                var order = await _dbContext.Orders
                    .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customer.Id);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                return Ok(new
                {
                    success = true,
                    status = order.Status.ToString(),
                    paymentStatus = order.PaymentStatus.ToString(),
                    orderNumber = order.OrderNumber,
                    totalAmount = order.TotalAmount,
                    updatedAt = order.UpdatedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order status");
                return StatusCode(500, new { error = "Failed to get order status" });
            }
        }

        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var customer = await _dbContext.Customers
                    .FirstOrDefaultAsync(c => c.IdentityUserId == userId);

                if (customer == null)
                    return Unauthorized(new { error = "Customer not found" });

                var query = _dbContext.Orders
                    .Include(o => o.OrderLines)
                    .Where(o => o.CustomerId == customer.Id)
                    .OrderByDescending(o => o.CreatedAt);

                var totalCount = await query.CountAsync();
                var orders = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(o => new
                    {
                        id = o.Id,
                        orderNumber = o.OrderNumber,
                        totalAmount = o.TotalAmount,
                        status = o.Status.ToString(),
                        paymentStatus = o.PaymentStatus.ToString(),
                        createdAt = o.CreatedAt,
                        itemsCount = o.OrderLines.Sum(ol => ol.Quantity)
                    })
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = orders,
                    pagination = new
                    {
                        page,
                        pageSize,
                        totalCount,
                        totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting my orders");
                return StatusCode(500, new { error = "Failed to get orders" });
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
        public decimal? ShippingCost { get; set; }
        public string? ShippingMethod { get; set; }
        public string? Notes { get; set; }
        public string? PaymentMethod { get; set; }
    }
}