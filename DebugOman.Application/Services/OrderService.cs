using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Application.ViewModels.Orders;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class OrderService(
        IEmployeeCommissionService commissionService,
        IUnitOfWork unitOfWork,
        IOrderNotificationService orderNotificationService) : IOrderService
    {
        public async Task<OrderDetailsViewModel?> GetOrderByIdAsync(int id)
        {
            var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                predicate: o => o.Id == id && !o.IsDeleted,
                include: q => q
                    .Include(o => o.Customer)
                    .Include(o => o.Cashier)
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Product),
                asNoTracking: true);

            if (order == null)
                return null;

            return MapToOrderDetailsViewModel(order);
        }

        public async Task<IEnumerable<OrderDetailsViewModel>> GetAllOrdersAsync(DateTime? fromDate = null, DateTime? toDate = null, OrderStatus? status = null)
        {
            var ordersQuery = await unitOfWork.Repository<Order>().GetAllAsync(
                predicate: o => !o.IsDeleted,
                include: q => q
                    .Include(o => o.Customer)
                    .Include(o => o.Cashier)
                    .Include(o => o.OrderLines),
                asNoTracking: true);

            var query = ordersQuery.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(o => o.OrderDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(o => o.OrderDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            var orders = query.OrderByDescending(o => o.OrderDate).ToList();
            return orders.Select(MapToOrderDetailsViewModel);
        }

        public async Task<List<SelectListItem>> GetOrdersSelectListAsync()
        {
            return await unitOfWork.Repository<Order>()
                .Query()
                .Where(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new SelectListItem
                {
                    Value = o.Id.ToString(),
                    Text = $"{o.OrderNumber} - {o.OrderDate:yyyy-MM-dd}"
                })
                .ToListAsync();
        }
        public async Task<IEnumerable<OrderLine>> GetOrderLinesAsync(int orderId)
        {
            return await unitOfWork.Repository<OrderLine>().GetAllAsync(
                predicate: ol => ol.OrderId == orderId,
                include: q => q.Include(ol => ol.Product),
                asNoTracking: true);
        }

        public async Task<OrderDetailsViewModel> CreateOrderAsync(CreateOrderViewModel model)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                Customer? customer = null;
                if(model.CustomerId.HasValue)
                {
                    customer = await unitOfWork.Repository<Customer>()
                        .GetByIdAsync(model.CustomerId.Value);
                }
                var order = new Order
                {
                    OrderDate = DateTime.UtcNow,
                    CustomerId = model.CustomerId,
                    CustomerEmail = customer.Email,
                    CustomerName = customer.FullName,
                    CustomerPhone = customer.PhoneNumber,
                    PaymentMethod = model.PaymentMethod,
                    PaymentStatus = PaymentStatus.Pending,
                    ShippingAddress = model.ShippingAddress,
                    ShippingMethod = model.ShippingMethod,
                    ShippingCity = model.ShippingCity,
                    ShippingState = model.ShippingState,
                    ShippingZipCode = model.ShippingZipCode,
                    CreatedAt = DateTime.UtcNow,
                    Discount = model.Discount,
                    Tax = model.Tax,
                    ShippingCost = model.ShippingCost,
                    CashierId = model.CashierId,
                    Notes = model.Notes,
                    Source = model.Source,
                    Status = model.Status
                };

                if (model.CashierId.HasValue)
                {
                    var cashier = await unitOfWork.Repository<Employee>()
                        .GetByIdAsync(model.CashierId.Value);

                    if (cashier != null)
                        order.AppliedCommissionRate = cashier.CommissionRate;
                }

                var orderLines = new List<OrderLine>();

                foreach (var item in model.OrderItems)
                {
                    var product = await unitOfWork.Repository<Product>()
                        .GetByIdAsync(item.ProductId);

                    if (product == null)
                        throw new Exception($"Product {item.ProductId} not found");

                    if (product.IsDeleted)
                        throw new Exception($"Product '{product.Name}' is deleted");

                    if (!product.IsActive || !product.IsPublished)
                        throw new Exception($"Product '{product.Name}' is not available");

                    var inventory = await unitOfWork.Repository<Inventory>()
                        .FirstOrDefaultAsync(i => i.ProductId == item.ProductId, asNoTracking: false);

                    if (inventory == null)
                    {
                        inventory = new Inventory
                        {
                            ProductId = item.ProductId,
                            Quantity = 0,
                            ReservedQuantity = 0,
                            SoldQuantity = 0,
                            MinimumStockThreshold = 5,
                            StockStatus = StockStatus.OutOfStock,
                            UpdatedAt = DateTime.UtcNow
                        };
                        await unitOfWork.Repository<Inventory>().AddAsync(inventory);
                    }

                    int available = inventory.Quantity - inventory.ReservedQuantity;

                    if (available < item.Quantity)
                        throw new Exception($"Insufficient stock for {product.Name}. Available: {available}");

                    inventory.ReservedQuantity += item.Quantity;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    unitOfWork.Repository<Inventory>().Update(inventory);

                    var line = new OrderLine
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        ProductNameSnapshot = product.Name,
                        UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : product.Price
                    };

                    line.TotalPrice = line.Quantity * line.UnitPrice;
                    orderLines.Add(line);
                }

                await unitOfWork.SaveChangesAsync();

                order.SubTotal = orderLines.Sum(x => x.TotalPrice);
                order.TotalAmount = order.SubTotal - order.Discount + order.Tax + order.ShippingCost;

                await unitOfWork.Repository<Order>().AddAsync(order);
                await unitOfWork.SaveChangesAsync();

                foreach (var line in orderLines)
                {
                    line.OrderId = order.Id;
                    await unitOfWork.Repository<OrderLine>().AddAsync(line);
                }

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                var createdOrder = await GetOrderByIdAsync(order.Id);
                return createdOrder!;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<OrderDetailsViewModel> UpdateOrderAsync(EditOrderViewModel model)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                    predicate: o => o.Id == model.Id && !o.IsDeleted,
                    include: q => q
                        .Include(o => o.OrderLines)
                        .Include(o => o.Customer)
                        .Include(o => o.Cashier),
                    asNoTracking: false);

                if (order == null)
                    throw new Exception("Order not found");

                // فقط الطلبات في حالة Draft أو Pending يمكن تعديلها
                if (order.Status != OrderStatus.Draft && order.Status != OrderStatus.Pending)
                    throw new Exception($"Cannot edit order with status: {order.Status}");

                // تحديث معلومات الطلب الأساسية
                order.CustomerId = model.CustomerId;
                order.CashierId = model.CashierId;
                order.OrderDate = model.OrderDate;
                order.Source = model.Source;
                order.Discount = model.Discount;
                order.Tax = model.Tax;
                order.ShippingCost = model.ShippingCost;
                order.Notes = model.Notes;
                order.UpdatedAt = DateTime.UtcNow;

                // حذف العناصر القديمة
                var existingItems = order.OrderLines.ToList();
                foreach (var item in existingItems)
                {
                    unitOfWork.Repository<OrderLine>().Delete(item);
                }

                // إضافة العناصر الجديدة
                var orderLines = new List<OrderLine>();
                foreach (var item in model.OrderItems)
                {
                    var product = await unitOfWork.Repository<Product>().GetByIdAsync(item.ProductId);
                    if (product == null)
                        throw new Exception($"Product {item.ProductId} not found");

                    var line = new OrderLine
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        ProductNameSnapshot = product.Name,
                        TotalPrice = item.Quantity * item.UnitPrice
                    };

                    orderLines.Add(line);
                    await unitOfWork.Repository<OrderLine>().AddAsync(line);
                }

                // إعادة حساب المجاميع
                order.SubTotal = orderLines.Sum(x => x.TotalPrice);
                order.TotalAmount = order.SubTotal - order.Discount + order.Tax + order.ShippingCost;

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetOrderByIdAsync(order.Id);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<OrderDetailsViewModel> UpdateOrderStatusAsync(int orderId, OrderStatus status, bool sendNotification = true)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                    predicate: o => o.Id == orderId && !o.IsDeleted,
                    include: q => q
                        .Include(o => o.OrderLines)
                        .Include(o => o.Customer)
                        .Include(o => o.Cashier),
                    asNoTracking: false);

                if (order == null)
                    throw new Exception("Order not found");

                var oldStatus = order.Status;

                if (!IsValidStatusTransition(oldStatus, status))
                    throw new Exception($"Invalid status transition from {oldStatus} to {status}");

                if (status == OrderStatus.Confirmed && oldStatus == OrderStatus.Pending)
                {
                    if (order.CashierId.HasValue && order.AppliedCommissionRate > 0)
                    {
                        order.CashierCommission = order.TotalAmount * (order.AppliedCommissionRate / 100);
                        await commissionService.AddOrderCommissionAsync(
                            order.CashierId.Value,
                            order.Id,
                            order.TotalAmount);
                    }
                }
                else if (status == OrderStatus.Shipped && oldStatus == OrderStatus.ReadyToShip)
                {
                    order.ShippedDate = DateTime.UtcNow;
                    await UpdateSoldQuantitiesAsync(orderId);
                    await ReleaseReservedStockAsync(orderId);
                }
                else if (status == OrderStatus.Delivered && oldStatus == OrderStatus.Shipped)
                {
                    order.DeliveredDate = DateTime.UtcNow;
                }
                else if (status == OrderStatus.Cancelled && oldStatus != OrderStatus.Cancelled)
                {
                    await ReleaseReservedStockAsync(orderId);
                    if (oldStatus == OrderStatus.Shipped || oldStatus == OrderStatus.Delivered || oldStatus == OrderStatus.Completed)
                        await ReverseSoldQuantitiesAsync(orderId);
                }

                order.Status = status;
                order.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Order>().Update(order);
                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                try
                {
                    if (sendNotification)
                    {
                        var orderForNotification = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                            predicate: o => o.Id == orderId,
                            include: q => q
                                .Include(o => o.OrderLines)
                                .Include(o => o.Customer),
                            asNoTracking: true);

                        if (orderForNotification != null)
                        {
                            await orderNotificationService.SendOrderStatusChangedNotificationAsync(
                                orderForNotification,
                                oldStatus,
                                status);
                        }
                    }
                }
                catch (Exception emailEx)
                {
                }
                // ======================================================

                return (await GetOrderByIdAsync(orderId))!;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<OrderDetailsViewModel> UpdatePaymentStatusAsync(int orderId, PaymentStatus paymentStatus, string? paymentMethod = null)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                    predicate: o => o.Id == orderId && !o.IsDeleted,
                    include: q => q.Include(o => o.OrderLines),
                    asNoTracking: false);

                if (order == null)
                    throw new Exception("Order not found");

                if (paymentStatus == PaymentStatus.Paid && order.PaymentStatus != PaymentStatus.Paid)
                {
                    await UpdateSoldQuantitiesAsync(orderId);
                    await ReleaseReservedStockAsync(orderId);

                    if (order.Status == OrderStatus.Pending)
                    {
                        order.Status = OrderStatus.Confirmed;
                        if (order.CashierId.HasValue && order.AppliedCommissionRate > 0)
                        {
                            order.CashierCommission = order.TotalAmount * (order.AppliedCommissionRate / 100);
                            await commissionService.AddOrderCommissionAsync(
                                order.CashierId.Value,
                                order.Id,
                                order.TotalAmount);
                        }
                    }

                    var existingInvoice = await unitOfWork.Repository<Invoice>().FirstOrDefaultAsync(
                        predicate: i => i.OrderId == orderId,
                        asNoTracking: true);

                    if (existingInvoice == null)
                        await GenerateInvoiceForOrderAsync(orderId);
                }

                order.PaymentStatus = paymentStatus;
                if (!string.IsNullOrEmpty(paymentMethod))
                    order.PaymentMethod = paymentMethod;
                order.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Order>().Update(order);
                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return (await GetOrderByIdAsync(orderId))!;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDetailsViewModel> SubmitOrderAsync(int orderId)
            => await UpdateOrderStatusAsync(orderId, OrderStatus.Pending);

        public async Task<OrderDetailsViewModel> ConfirmOrderAsync(int orderId)
            => await UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed);

        public async Task<bool> CancelOrderAsync(int orderId, string reason)
        {
            using var transaction = await unitOfWork.BeginTransactionAsync();
            try
            {
                var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                    predicate: o => o.Id == orderId && !o.IsDeleted,
                    include: q => q.Include(o => o.OrderLines),
                    asNoTracking: false);

                if (order == null)
                    return false;

                if (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Cancelled)
                    throw new Exception($"Cannot cancel order with status: {order.Status}");

                await ReleaseReservedStockAsync(orderId);
                if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Completed)
                    await ReverseSoldQuantitiesAsync(orderId);

                order.Status = OrderStatus.Cancelled;
                order.Notes = string.IsNullOrEmpty(order.Notes) ? $"Cancelled: {reason}" : $"{order.Notes}\nCancelled: {reason}";
                order.UpdatedAt = DateTime.UtcNow;

                unitOfWork.Repository<Order>().Update(order);
                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteOrderAsync(int id)
        {
            var order = await unitOfWork.Repository<Order>().GetByIdAsync(id);
            if (order == null)
                return false;

            order.IsDeleted = true;
            order.DeletedAt = DateTime.UtcNow;
            order.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Repository<Order>().Update(order);
            await unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<Invoice> GenerateInvoiceFromOrderAsync(int orderId, int? cashierId = null)
        {
            var invoice = await GenerateInvoiceForOrderAsync(orderId);
            if (invoice == null)
                throw new Exception("Failed to generate invoice");
            return invoice;
        }

        public async Task<decimal> GetTotalSalesAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var orders = await GetAllOrdersAsync(fromDate, toDate);
            return orders.Where(o => o.Status == OrderStatus.Completed || o.Status == OrderStatus.Delivered).Sum(o => o.TotalAmount);
        }

        public async Task<int> GetOrdersCountAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var orders = await GetAllOrdersAsync(fromDate, toDate);
            return orders.Count();
        }

        public async Task<Dictionary<string, int>> GetOrdersByStatusAsync()
        {
            var orders = await GetAllOrdersAsync();
            return orders.GroupBy(o => o.Status.ToString()).ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<string, decimal>> GetDailySalesAsync(int days = 30)
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);
            var orders = await GetAllOrdersAsync(fromDate, null);
            return orders
                .Where(o => o.Status == OrderStatus.Completed || o.Status == OrderStatus.Delivered)
                .GroupBy(o => o.OrderDate.ToString("yyyy-MM-dd"))
                .ToDictionary(g => g.Key, g => g.Sum(o => o.TotalAmount));
        }

        public async Task<byte[]> ExportOrdersToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var orders = await GetAllOrdersAsync(fromDate, toDate);
            var csv = new StringBuilder();
            csv.AppendLine("Order Number,Date,Source,Customer,Status,Payment Status,Subtotal,Discount,Tax,Shipping,Total,Cashier,Commission");

            foreach (var order in orders)
            {
                csv.AppendLine($"\"{order.OrderNumber}\",\"{order.OrderDate:yyyy-MM-dd HH:mm}\",\"{order.Source}\",\"{order.Customer?.FullName ?? "Walk-in"}\",\"{order.Status}\",\"{order.PaymentStatus}\",{order.SubTotal},{order.Discount},{order.Tax},{order.ShippingCost},{order.TotalAmount},\"{order.Cashier?.FullName ?? "N/A"}\",{order.CashierCommission}");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        #region Private Helper Methods

        private OrderDetailsViewModel MapToOrderDetailsViewModel(Order order)
        {
            return new OrderDetailsViewModel
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                Source = order.Source,
                OrderDate = order.OrderDate,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,
                SubTotal = order.SubTotal,
                Discount = order.Discount,
                Tax = order.Tax,
                CouponDiscountAmount = order.CouponDiscountAmount,
                CouponCode = order.CouponCode,
                ShippingCost = order.ShippingCost,
                TotalAmount = order.TotalAmount,
                ShippingMethod = order.ShippingMethod,
                ShippedDate = order.ShippedDate,
                DeliveredDate = order.DeliveredDate,
                Notes = order.Notes,
                AppliedCommissionRate = order.AppliedCommissionRate,
                CashierCommission = order.CashierCommission,
                Customer = order.Customer != null ? new CustomerViewModel
                {
                    Id = order.CustomerId ?? 0,
                    FullName = order.Customer.FullName,
                    Email = order.Customer.Email,
                    PhoneNumber = order.Customer.PhoneNumber
                } : null,
                Cashier = order.Cashier != null ? new CashierViewModel
                {
                    Id = order.CashierId ?? 0,
                    FullName = order.Cashier.FullName
                } : null,
                AllowedStatusTransitions = GetAllowedTransitions(order.Status),
                OrderLines = order.OrderLines.Select(line => new OrderLineViewModel
                {
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    TotalPrice = line.TotalPrice,
                    ProductNameSnapshot = line.ProductNameSnapshot,
                    Product = line.Product != null ? new ProductViewModel
                    {
                        Id = line.ProductId,
                        Name = line.Product.Name,
                        Sku = line.Product.Sku
                    } : null
                }).ToList()
            };
        }

        private bool IsValidStatusTransition(OrderStatus from, OrderStatus to)
        {
            var allowedTransitions = new Dictionary<OrderStatus, List<OrderStatus>>
            {
                { OrderStatus.Draft, new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Cancelled } },
                { OrderStatus.Pending, new List<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled } },
                { OrderStatus.Confirmed, new List<OrderStatus> { OrderStatus.Processing, OrderStatus.Cancelled } },
                { OrderStatus.Processing, new List<OrderStatus> { OrderStatus.ReadyToShip, OrderStatus.Cancelled } },
                { OrderStatus.ReadyToShip, new List<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled } },
                { OrderStatus.Shipped, new List<OrderStatus> { OrderStatus.Delivered, OrderStatus.Cancelled } },
                { OrderStatus.Delivered, new List<OrderStatus> { OrderStatus.Completed, OrderStatus.Cancelled } },
                { OrderStatus.Completed, new List<OrderStatus>() },
                { OrderStatus.Cancelled, new List<OrderStatus>() }
            };

            return allowedTransitions.ContainsKey(from) && allowedTransitions[from].Contains(to);
        }

        private List<OrderStatus> GetAllowedTransitions(OrderStatus currentStatus)
        {
            return currentStatus switch
            {
                OrderStatus.Draft => new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Cancelled },
                OrderStatus.Pending => new List<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled },
                OrderStatus.Confirmed => new List<OrderStatus> { OrderStatus.Processing, OrderStatus.Cancelled },
                OrderStatus.Processing => new List<OrderStatus> { OrderStatus.ReadyToShip, OrderStatus.Cancelled },
                OrderStatus.ReadyToShip => new List<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled },
                OrderStatus.Shipped => new List<OrderStatus> { OrderStatus.Delivered, OrderStatus.Cancelled },
                OrderStatus.Delivered => new List<OrderStatus> { OrderStatus.Completed, OrderStatus.Cancelled },
                _ => new List<OrderStatus>()
            };
        }

        private async Task<Invoice?> GenerateInvoiceForOrderAsync(int orderId)
        {
            var order = await unitOfWork.Repository<Order>().FirstOrDefaultAsync(
                predicate: x => x.Id == orderId,
                include: q => q.Include(o => o.OrderLines).ThenInclude(ol => ol.Product),
                asNoTracking: false);

            if (order == null || order.Id == 0)
                return null;

            var existingInvoice = await unitOfWork.Repository<Invoice>().FirstOrDefaultAsync(
                predicate: i => i.OrderId == orderId,
                asNoTracking: true);

            if (existingInvoice != null && existingInvoice.Id > 0)
                return existingInvoice;

            var orderLines = order.OrderLines;
            if (!orderLines.Any())
                return null;


            var invoice = new Invoice
            {
                OrderId = orderId,
                CustomerId = order.CustomerId,
                CashierId = order.CashierId,
                InvoiceDate = DateTime.UtcNow,
                Status = InvoiceStatus.Issued,
                PaymentStatus = order.PaymentStatus,
                SubTotal = order.SubTotal,
                Discount = order.Discount,
                Tax = order.Tax,
                ShippingCost = order.ShippingCost,
                TotalAmount = order.TotalAmount,
                PaidAmount = order.PaymentStatus == PaymentStatus.Paid ? order.TotalAmount : 0,
                Notes = $"Auto-generated from order {order.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            };

            await unitOfWork.Repository<Invoice>().AddAsync(invoice);
            await unitOfWork.SaveChangesAsync();

            foreach (var orderLine in orderLines)
            {
                var invoiceItem = new InvoiceItem
                {
                    InvoiceId = invoice.Id,
                    ProductId = orderLine.ProductId,
                    ProductNameSnapshot = orderLine.ProductNameSnapshot ?? orderLine.Product?.Name ?? "N/A",
                    Quantity = orderLine.Quantity,
                    UnitPrice = orderLine.UnitPrice,
                    TotalPrice = orderLine.TotalPrice
                };
                await unitOfWork.Repository<InvoiceItem>().AddAsync(invoiceItem);
            }

            await unitOfWork.SaveChangesAsync();
            return invoice;
        }

        private async Task ReleaseReservedStockAsync(int orderId)
        {
            var orderLines = await GetOrderLinesAsync(orderId);
            foreach (var line in orderLines)
            {
                var inventory = await unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(
                    predicate: i => i.ProductId == line.ProductId,
                    asNoTracking: false);
                if (inventory != null)
                {
                    inventory.ReservedQuantity -= line.Quantity;
                    if (inventory.ReservedQuantity < 0)
                        inventory.ReservedQuantity = 0;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    unitOfWork.Repository<Inventory>().Update(inventory);
                }
            }
            await unitOfWork.SaveChangesAsync();
        }

        private async Task UpdateSoldQuantitiesAsync(int orderId)
        {
            var orderLines = await GetOrderLinesAsync(orderId);
            foreach (var line in orderLines)
            {
                var inventory = await unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(
                    predicate: i => i.ProductId == line.ProductId,
                    asNoTracking: false);
                if (inventory != null)
                {
                    inventory.SoldQuantity += line.Quantity;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    unitOfWork.Repository<Inventory>().Update(inventory);
                }
            }
            await unitOfWork.SaveChangesAsync();
        }

        private async Task ReverseSoldQuantitiesAsync(int orderId)
        {
            var orderLines = await GetOrderLinesAsync(orderId);
            foreach (var line in orderLines)
            {
                var inventory = await unitOfWork.Repository<Inventory>().FirstOrDefaultAsync(
                    predicate: i => i.ProductId == line.ProductId,
                    asNoTracking: false);
                if (inventory != null)
                {
                    inventory.SoldQuantity -= line.Quantity;
                    if (inventory.SoldQuantity < 0)
                        inventory.SoldQuantity = 0;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    unitOfWork.Repository<Inventory>().Update(inventory);
                }
            }
            await unitOfWork.SaveChangesAsync();
        }

        private void UpdateStockStatus(Inventory inventory)
        {
            int availableQuantity = inventory.Quantity - inventory.ReservedQuantity;
            if (availableQuantity <= 0)
                inventory.StockStatus = StockStatus.OutOfStock;
            else if (availableQuantity <= inventory.MinimumStockThreshold)
                inventory.StockStatus = StockStatus.LowStock;
            else
                inventory.StockStatus = StockStatus.InStock;
        }

        


        #endregion
    }
}