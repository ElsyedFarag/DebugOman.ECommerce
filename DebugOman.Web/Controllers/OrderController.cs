using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using DebugOman.Application.Pdf;
using DebugOman.Application.Interfaces;

namespace DebugOman.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class OrderController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IInvoiceService _invoiceService;
        private readonly IPaymentService _paymentService;
        private readonly ILogger<OrderController> _logger;
        private readonly ICouponService _couponService;

        public OrderController(
            ApplicationDbContext dbContext,
            IInvoiceService invoiceService,
            IPaymentService paymentService,
            ILogger<OrderController> logger,
            ICouponService couponService)
        {
            _dbContext = dbContext;
            _invoiceService = invoiceService;
            _paymentService = paymentService;
            _logger = logger;
            _couponService = couponService;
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

                var customer = await _dbContext.Customers
                    .FirstOrDefaultAsync(c => c.IdentityUserId == userId);

                if (customer == null)
                    return Unauthorized(new { error = "Customer not found" });

                var cart = await _dbContext.Carts
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                            .ThenInclude(p => p.Inventories)
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                            .ThenInclude(p => p.Variants)
                    .AsNoTracking() // Add this to avoid tracking
                    .FirstOrDefaultAsync(c => c.CustomerId == customer.IdentityUserId && !c.IsCheckedOut);

                if (cart == null)
                    return NotFound(new { error = "No active cart found. Please add items to your cart first." });

                if (cart.Items == null || !cart.Items.Any())
                    return BadRequest(new { error = "Cart is empty. Please add items to your cart." });

                using var transaction = await _dbContext.Database.BeginTransactionAsync();

                try
                {
                    // Check stock availability
                    foreach (var cartItem in cart.Items)
                    {
                        bool stockAvailable = await CheckAndReserveStock(cartItem);
                        if (!stockAvailable)
                        {
                            return BadRequest(new { error = $"Insufficient stock for product: {cartItem.ProductNameSnapshot}" });
                        }
                    }

                    decimal subTotal = 0;
                    decimal totalTax = 0;
                    decimal totalDiscount = 0;
                    const decimal taxRate = 0.05m;

                    var invoiceItemsList = new List<InvoiceItem>();

                    foreach (var cartItem in cart.Items)
                    {
                        var unitPrice = cartItem.UnitPrice;
                        var itemTotal = unitPrice * cartItem.Quantity;
                        var itemTax = itemTotal * taxRate;

                        subTotal += itemTotal;
                        totalTax += itemTax;

                        invoiceItemsList.Add(new InvoiceItem
                        {
                            ProductId = cartItem.ProductId,
                            ProductNameSnapshot = cartItem.ProductNameSnapshot,
                            Quantity = cartItem.Quantity,
                            UnitPrice = unitPrice,
                            TotalPrice = itemTotal
                        });
                    }

                    // ================================================
                    // COUPON HANDLING SECTION - FIXED
                    // ================================================
                    Coupon? appliedCoupon = null;
                    decimal couponDiscountAmount = 0;
                    string? couponCode = null;

                    // Check if coupon is already applied to cart
                    if (!string.IsNullOrEmpty(cart.AppliedCouponCode))
                    {
                        couponCode = cart.AppliedCouponCode;
                        var validation = await _couponService.ValidateCouponAsync(
                            couponCode,
                            subTotal,
                            customer.IdentityUserId);

                        if (validation.IsValid)
                        {
                            appliedCoupon = validation.Coupon;
                            couponDiscountAmount = validation.DiscountAmount;
                            totalDiscount = couponDiscountAmount;

                            _logger.LogInformation("Coupon {CouponCode} applied from cart. Discount: {DiscountAmount}",
                                couponCode, couponDiscountAmount);
                        }
                        else
                        {
                            // Don't track cart here - just update directly
                            var cartToUpdate = await _dbContext.Carts
                                .FirstOrDefaultAsync(c => c.Id == cart.Id);

                            if (cartToUpdate != null)
                            {
                                cartToUpdate.AppliedCouponCode = null;
                                cartToUpdate.AppliedCouponId = null;
                                cartToUpdate.CouponDiscount = 0;
                                await _dbContext.SaveChangesAsync();
                            }

                            _logger.LogWarning("Coupon {CouponCode} is no longer valid: {ErrorMessage}",
                                couponCode, validation.ErrorMessage);
                        }
                    }
                    else if (!string.IsNullOrEmpty(request.CouponCode))
                    {
                        couponCode = request.CouponCode.ToUpperInvariant();
                        var validation = await _couponService.ValidateCouponAsync(
                            couponCode,
                            subTotal,
                            customer.IdentityUserId);

                        if (validation.IsValid)
                        {
                            appliedCoupon = validation.Coupon;
                            couponDiscountAmount = validation.DiscountAmount;
                            totalDiscount = couponDiscountAmount;

                            // Update cart without tracking conflict
                            var cartToUpdate = await _dbContext.Carts
                                .FirstOrDefaultAsync(c => c.Id == cart.Id);

                            if (cartToUpdate != null)
                            {
                                cartToUpdate.AppliedCouponCode = couponCode;
                                cartToUpdate.AppliedCouponId = appliedCoupon?.Id;
                                cartToUpdate.CouponDiscount = couponDiscountAmount;
                                await _dbContext.SaveChangesAsync();
                            }

                            _logger.LogInformation("Coupon {CouponCode} applied from request. Discount: {DiscountAmount}",
                                couponCode, couponDiscountAmount);
                        }
                        else
                        {
                            _logger.LogWarning("Coupon {CouponCode} validation failed: {ErrorMessage}",
                                couponCode, validation.ErrorMessage);
                        }
                    }

                    decimal shippingCost = request.ShippingCost ?? 0;
                    string shippingMethod = request.ShippingMethod ?? "standard";
                    decimal discountedSubtotal = subTotal - totalDiscount;
                    decimal totalAmount = discountedSubtotal + totalTax + shippingCost;

                    // ================================================
                    // CREATE ORDER
                    // ================================================
                    var order = new Order
                    {
                        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                        Source = OrderSource.Online,
                        CustomerId = customer.Id,
                        CustomerName = request.CustomerName ?? cart.Items.FirstOrDefault()?.ProductNameSnapshot,
                        CustomerEmail = request.CustomerEmail ?? customer.Email,
                        CustomerPhone = request.CustomerPhone,
                        ShippingAddress = request.ShippingAddress,
                        ShippingCity = request.ShippingCity,
                        ShippingState = request.ShippingState,
                        ShippingZipCode = request.ShippingZipCode,
                        Status = OrderStatus.Pending,
                        OrderDate = DateTime.UtcNow,
                        SubTotal = subTotal,
                        Discount = totalDiscount,
                        Tax = totalTax,
                        Notes = BuildOrderNotes(request.Notes, couponCode, couponDiscountAmount),
                        PaymentMethod = request.PaymentMethod,
                        ShippingCost = shippingCost,
                        ShippingMethod = shippingMethod,
                        TotalAmount = totalAmount,
                        PaymentStatus = PaymentStatus.Pending,
                        CreatedAt = DateTime.UtcNow,
                        CouponCode = couponCode,
                        CouponDiscountAmount = couponDiscountAmount
                    };

                    await _dbContext.Orders.AddAsync(order);
                    await _dbContext.SaveChangesAsync();

                    // Create order lines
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
                    }

                    // Record coupon usage using ICouponService
                    if (appliedCoupon != null && couponDiscountAmount > 0)
                    {
                        await _couponService.ApplyCouponAsync(
                            appliedCoupon.Id,
                            customer.IdentityUserId,
                            order.CustomerEmail ?? customer.Email ?? string.Empty,
                            couponDiscountAmount,
                            subTotal,
                            order.Id);
                    }

                    // ================================================
                    // CREATE INVOICE
                    // ================================================
                    var invoice = new Invoice
                    {
                        OrderId = order.Id,
                        CustomerId = customer.Id,
                        InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                        InvoiceDate = DateTime.UtcNow,
                        DueDate = DateTime.UtcNow.AddDays(7),
                        Status = InvoiceStatus.Draft,
                        PaymentStatus = PaymentStatus.Pending,
                        SubTotal = subTotal,
                        Discount = totalDiscount,
                        Tax = totalTax,
                        ShippingCost = shippingCost,
                        TotalAmount = totalAmount,
                        PaidAmount = 0,
                        Notes = $"Invoice for Order #{order.OrderNumber}" +
                                (couponCode != null ? $"\nCoupon Applied: {couponCode} (Saved: {couponDiscountAmount:C})" : ""),
                        CreatedAt = DateTime.UtcNow
                    };

                    await _dbContext.Invoices.AddAsync(invoice);
                    await _dbContext.SaveChangesAsync();

                    foreach (var invoiceItem in invoiceItemsList)
                    {
                        invoiceItem.InvoiceId = invoice.Id;
                        await _dbContext.InvoiceItems.AddAsync(invoiceItem);
                    }

                    // Mark cart as checked out - get fresh instance
                    var cartToCheckout = await _dbContext.Carts
                        .FirstOrDefaultAsync(c => c.Id == cart.Id);

                    if (cartToCheckout != null)
                    {
                        cartToCheckout.IsCheckedOut = true;
                        _dbContext.Carts.Update(cartToCheckout);
                    }

                    await _dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();

                    _logger.LogInformation("Order and Invoice created successfully. OrderId: {OrderId}, InvoiceId: {InvoiceId}, Coupon: {CouponCode}, Discount: {DiscountAmount}",
                        order.Id, invoice.Id, couponCode ?? "None", couponDiscountAmount);

                    return Ok(new
                    {
                        success = true,
                        orderId = order.Id,
                        orderNumber = order.OrderNumber,
                        invoiceId = invoice.Id,
                        invoiceNumber = invoice.InvoiceNumber,
                        totalAmount = order.TotalAmount,
                        subtotal = subTotal,
                        discount = totalDiscount,
                        tax = totalTax,
                        shippingCost = shippingCost,
                        couponCode = couponCode,
                        couponDiscount = couponDiscountAmount,
                        message = "Order created successfully" +
                                 (couponCode != null ? $" Coupon {couponCode} applied saving {couponDiscountAmount:C}" : "")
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
                        .ThenInclude(i => i.InvoiceItems)
                            .ThenInclude(ii => ii.Product)
                    .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customer.Id);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                var invoice = order.Invoices?.FirstOrDefault();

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
                        discount = order.Discount,
                        tax = order.Tax,
                        shippingCost = order.ShippingCost,
                        shippingMethod = order.ShippingMethod,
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
                        couponCode = order.CouponCode,
                        couponDiscountAmount = order.CouponDiscountAmount,
                        items = order.OrderLines.Select(ol => new
                        {
                            productId = ol.ProductId,
                            productName = ol.ProductNameSnapshot,
                            variantName = ol.VariantNameSnapshot,
                            quantity = ol.Quantity,
                            unitPrice = ol.UnitPrice,
                            totalPrice = ol.TotalPrice
                        }),
                        invoice = invoice != null ? new
                        {
                            id = invoice.Id,
                            invoiceNumber = invoice.InvoiceNumber,
                            invoiceDate = invoice.InvoiceDate,
                            dueDate = invoice.DueDate,
                            status = invoice.Status.ToString(),
                            paymentStatus = invoice.PaymentStatus.ToString(),
                            subtotal = invoice.SubTotal,
                            discount = invoice.Discount,
                            tax = invoice.Tax,
                            shippingCost = invoice.ShippingCost,
                            totalAmount = invoice.TotalAmount,
                            paidAmount = invoice.PaidAmount,
                            remainingAmount = invoice.RemainingAmount,
                            notes = invoice.Notes,
                            items = invoice.InvoiceItems?.Select(ii => new
                            {
                                productId = ii.ProductId,
                                productName = ii.ProductNameSnapshot,
                                quantity = ii.Quantity,
                                unitPrice = ii.UnitPrice,
                                totalPrice = ii.TotalPrice
                            })
                        } : null
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order by id");
                return StatusCode(500, new { error = "Failed to get order", details = ex.Message });
            }
        }

        [HttpGet("by-number/{orderNumber}")]
        public async Task<IActionResult> GetOrderByOrderNumber(string orderNumber)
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
                        .ThenInclude(i => i.InvoiceItems)
                            .ThenInclude(ii => ii.Product)
                    .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber && o.CustomerId == customer.Id);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                var invoice = order.Invoices?.FirstOrDefault();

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
                        discount = order.Discount,
                        tax = order.Tax,
                        shippingCost = order.ShippingCost,
                        shippingMethod = order.ShippingMethod,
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
                        couponCode = order.CouponCode,
                        couponDiscountAmount = order.CouponDiscountAmount,
                        items = order.OrderLines.Select(ol => new
                        {
                            productId = ol.ProductId,
                            productName = ol.ProductNameSnapshot,
                            variantName = ol.VariantNameSnapshot,
                            quantity = ol.Quantity,
                            unitPrice = ol.UnitPrice,
                            totalPrice = ol.TotalPrice
                        }),
                        invoice = invoice != null ? new
                        {
                            id = invoice.Id,
                            invoiceNumber = invoice.InvoiceNumber,
                            invoiceDate = invoice.InvoiceDate,
                            dueDate = invoice.DueDate,
                            status = invoice.Status.ToString(),
                            paymentStatus = invoice.PaymentStatus.ToString(),
                            subtotal = invoice.SubTotal,
                            discount = invoice.Discount,
                            tax = invoice.Tax,
                            shippingCost = invoice.ShippingCost,
                            totalAmount = invoice.TotalAmount,
                            paidAmount = invoice.PaidAmount,
                            remainingAmount = invoice.RemainingAmount,
                            notes = invoice.Notes,
                            items = invoice.InvoiceItems?.Select(ii => new
                            {
                                productId = ii.ProductId,
                                productName = ii.ProductNameSnapshot,
                                quantity = ii.Quantity,
                                unitPrice = ii.UnitPrice,
                                totalPrice = ii.TotalPrice
                            })
                        } : null
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order by order number");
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
                    .Include(o => o.Invoices)
                    .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customer.Id);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                var invoice = order.Invoices?.FirstOrDefault();

                return Ok(new
                {
                    success = true,
                    status = order.Status.ToString(),
                    paymentStatus = order.PaymentStatus.ToString(),
                    orderNumber = order.OrderNumber,
                    totalAmount = order.TotalAmount,
                    updatedAt = order.UpdatedAt,
                    couponCode = order.CouponCode,
                    couponDiscountAmount = order.CouponDiscountAmount,
                    invoice = invoice != null ? new
                    {
                        invoiceNumber = invoice.InvoiceNumber,
                        invoiceStatus = invoice.Status.ToString(),
                        dueDate = invoice.DueDate,
                        remainingAmount = invoice.RemainingAmount
                    } : null
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order status");
                return StatusCode(500, new { error = "Failed to get order status" });
            }
        }

        [HttpGet("{id}/invoice")]
        public async Task<IActionResult> GetOrderInvoice(int id)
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

                var invoice = await _dbContext.Invoices
                    .Include(i => i.Order)
                    .Include(i => i.InvoiceItems)
                        .ThenInclude(ii => ii.Product)
                    .FirstOrDefaultAsync(i => i.OrderId == id && i.CustomerId == customer.Id);

                if (invoice == null)
                    return NotFound(new { error = "Invoice not found" });

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = invoice.Id,
                        invoiceNumber = invoice.InvoiceNumber,
                        invoiceDate = invoice.InvoiceDate,
                        dueDate = invoice.DueDate,
                        status = invoice.Status.ToString(),
                        paymentStatus = invoice.PaymentStatus.ToString(),
                        subtotal = invoice.SubTotal,
                        discount = invoice.Discount,
                        tax = invoice.Tax,
                        shippingCost = invoice.ShippingCost,
                        totalAmount = invoice.TotalAmount,
                        paidAmount = invoice.PaidAmount,
                        remainingAmount = invoice.RemainingAmount,
                        notes = invoice.Notes,
                        createdAt = invoice.CreatedAt,
                        paidAt = invoice.PaidAt,
                        order = invoice.Order != null ? new
                        {
                            id = invoice.Order.Id,
                            orderNumber = invoice.Order.OrderNumber,
                            orderDate = invoice.Order.OrderDate,
                            customerName = invoice.Order.CustomerName,
                            customerEmail = invoice.Order.CustomerEmail,
                            customerPhone = invoice.Order.CustomerPhone,
                            shippingAddress = invoice.Order.ShippingAddress,
                            shippingCity = invoice.Order.ShippingCity,
                            shippingState = invoice.Order.ShippingState,
                            shippingZipCode = invoice.Order.ShippingZipCode,
                            shippingMethod = invoice.Order.ShippingMethod,
                            couponCode = invoice.Order.CouponCode,
                            couponDiscountAmount = invoice.Order.CouponDiscountAmount
                        } : null,
                        items = invoice.InvoiceItems.Select(ii => new
                        {
                            productId = ii.ProductId,
                            productName = ii.ProductNameSnapshot,
                            quantity = ii.Quantity,
                            unitPrice = ii.UnitPrice,
                            totalPrice = ii.TotalPrice,
                            productImageUrl = ii.Product?.GetPrimaryImageUrl()
                        })
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting invoice for order {OrderId}", id);
                return StatusCode(500, new { error = "Failed to get invoice", details = ex.Message });
            }
        }

        [HttpGet("{orderId}/invoice/download")]
        public async Task<IActionResult> DownloadOrderInvoice(int orderId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var order = await _dbContext.Orders
                    .Include(o => o.Customer)
                    .Include(o => o.OrderLines)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.Customer!.IdentityUserId == userId);

                if (order == null)
                    return NotFound(new { error = "Order not found" });

                var invoice = await _invoiceService.GetInvoiceByOrderIdAsync(orderId);
                if (invoice == null)
                {
                    invoice = await _invoiceService.CreateInvoiceFromOrderAsync(orderId);
                }

                var payments = await _paymentService.GetPaymentsByInvoiceAsync(invoice.Id);
                var remaining = invoice.TotalAmount - payments.Sum(p => p.Amount);

                var pdfBytes = InvoicePdfDocument.Generate(invoice, payments, remaining);

                var fileName = $"Invoice-{invoice.InvoiceNumber}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading invoice");
                return StatusCode(500, new { error = "Failed to generate invoice" });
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
                    .Include(o => o.Invoices)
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
                        itemsCount = o.OrderLines.Sum(ol => ol.Quantity),
                        couponCode = o.CouponCode,
                        couponDiscountAmount = o.CouponDiscountAmount,
                        invoiceNumber = o.Invoices.FirstOrDefault() != null ? o.Invoices.First().InvoiceNumber : null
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

        // ================================================
        // PRIVATE METHODS
        // ================================================

        private async Task<bool> CheckAndReserveStock(CartItem cartItem)
        {
            if (cartItem.VariantId.HasValue && cartItem.VariantId.Value > 0)
            {
                var variant = await _dbContext.ProductVariants
                    .FirstOrDefaultAsync(v => v.Id == cartItem.VariantId.Value);

                if (variant == null || variant.AvailableQuantity < cartItem.Quantity)
                    return false;

                variant.Quantity -= cartItem.Quantity;
                variant.UpdatedAt = DateTime.UtcNow;

                var inventory = await _dbContext.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == cartItem.ProductId);

                if (inventory != null)
                {
                    inventory.ReservedQuantity += cartItem.Quantity;
                    inventory.UpdateStockStatus();
                }
            }
            else
            {
                var inventory = await _dbContext.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == cartItem.ProductId);

                if (inventory == null || inventory.AvailableQuantity < cartItem.Quantity)
                    return false;

                inventory.Reserve(cartItem.Quantity);
            }

            var reservation = new InventoryReservation
            {
                ProductId = cartItem.ProductId,
                Quantity = cartItem.Quantity,
                Reference = $"Order_{Guid.NewGuid().ToString().Substring(0, 8)}",
                Action = "Reserve",
                ReservationDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddMinutes(30),
                IsReleased = false
            };
            await _dbContext.InventoryReservations.AddAsync(reservation);

            _logger.LogInformation("Reserved {Quantity} units for product {ProductId}", cartItem.Quantity, cartItem.ProductId);
            return true;
        }

        private string BuildOrderNotes(string? userNotes, string? couponCode, decimal couponDiscount)
        {
            var notes = new List<string>();

            if (!string.IsNullOrEmpty(userNotes))
                notes.Add(userNotes);

            if (!string.IsNullOrEmpty(couponCode) && couponDiscount > 0)
                notes.Add($"Coupon Applied: {couponCode} (Saved: {couponDiscount:C})");

            return string.Join("\n\n", notes);
        }
    }

    // ================================================
    // REQUEST DTO
    // ================================================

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
        public string? CouponCode { get; set; }
        public decimal? CouponDiscount { get; set; }
    }
}