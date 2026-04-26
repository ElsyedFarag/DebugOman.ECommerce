using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Web.Areas.Admin.ViewModels.Orders;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<OrderLine> _orderLineRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Employee> _employeeRepository;
        private readonly IRepository<Inventory> _inventoryRepository;
        private readonly IRepository<Invoice> _invoiceRepository;
        private readonly IRepository<InvoiceItem> _invoiceItemRepository;
        private readonly IEmployeeCommissionService _commissionService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;

        public OrderService(
            IRepository<Order> orderRepository,
            IRepository<OrderLine> orderLineRepository,
            IRepository<Product> productRepository,
            IRepository<Employee> employeeRepository,
            IRepository<Inventory> inventoryRepository,
            IRepository<Invoice> invoiceRepository,
            IRepository<InvoiceItem> invoiceItemRepository,
            IEmployeeCommissionService commissionService,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService)
        {
            _orderRepository = orderRepository;
            _orderLineRepository = orderLineRepository;
            _productRepository = productRepository;
            _employeeRepository = employeeRepository;
            _inventoryRepository = inventoryRepository;
            _invoiceRepository = invoiceRepository;
            _invoiceItemRepository = invoiceItemRepository;
            _commissionService = commissionService;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
        }

        // ========================
        // Order CRUD Operations
        // ========================

        public async Task<Order?> GetOrderByIdAsync(int id)
        {
            return await _orderRepository.FirstOrDefaultAsync(
                predicate: o => o.Id == id && !o.IsDeleted,
                include: q => q
                    .Include(o => o.Customer)
                    .Include(o => o.Cashier)
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Product),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Order>> GetAllOrdersAsync(DateTime? fromDate = null, DateTime? toDate = null, OrderStatus? status = null)
        {
            var ordersQuery = await _orderRepository.GetAllAsync(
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

            return query.OrderByDescending(o => o.OrderDate).ToList();
        }

        public async Task<IEnumerable<OrderLine>> GetOrderLinesAsync(int orderId)
        {
            return await _orderLineRepository.GetAllAsync(
                predicate: ol => ol.OrderId == orderId,
                include: q => q.Include(ol => ol.Product),
                asNoTracking: true);
        }

        // ========================
        // Create Order (Core Method)
        // ========================

        public async Task<Order> CreateOrderAsync(Order order, List<OrderLine> orderLines, int? cashierId = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                // 1. Generate order number
                order.OrderNumber = await GenerateOrderNumberAsync();
                order.OrderDate = DateTime.UtcNow;
                order.CreatedAt = DateTime.UtcNow;
                order.IsDeleted = false;
                order.Status = OrderStatus.Draft;
                order.PaymentStatus = PaymentStatus.Pending;

                if (cashierId.HasValue)
                {
                    order.CashierId = cashierId;
                    var cashier = await _employeeRepository.GetByIdAsync(cashierId.Value);
                    if (cashier != null)
                        order.AppliedCommissionRate = cashier.CommissionRate;
                }

                // 2. Process order lines and validate inventory
                foreach (var line in orderLines)
                {
                    var product = await _productRepository.GetByIdAsync(line.ProductId);
                    if (product == null)
                        throw new Exception($"Product with ID {line.ProductId} not found");

                    if (product.IsDeleted)
                        throw new Exception($"Product '{product.Name}' is deleted");

                    if (!product.IsActive || !product.IsPublished)
                        throw new Exception($"Product '{product.Name}' is not available");

                    var inventory = await _inventoryRepository.FirstOrDefaultAsync(
                        predicate: i => i.ProductId == line.ProductId,
                        asNoTracking: false);

                    if (inventory == null)
                    {
                        inventory = new Inventory
                        {
                            ProductId = line.ProductId,
                            Quantity = 0,
                            ReservedQuantity = 0,
                            SoldQuantity = 0,
                            MinimumStockThreshold = 5,
                            StockStatus = StockStatus.OutOfStock,
                            UpdatedAt = DateTime.UtcNow
                        };
                        await _inventoryRepository.AddAsync(inventory);
                        await _unitOfWork.SaveChangesAsync();
                    }

                    int availableQuantity = inventory.Quantity - inventory.ReservedQuantity;
                    if (availableQuantity < line.Quantity)
                        throw new Exception($"Insufficient stock for {product.Name}. Available: {availableQuantity}");

                    // Reserve stock
                    inventory.ReservedQuantity += line.Quantity;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    _inventoryRepository.Update(inventory);

                    // Set line values
                    line.ProductNameSnapshot = product.Name;
                    line.UnitPrice = line.UnitPrice > 0 ? line.UnitPrice : product.Price;
                    line.TotalPrice = line.Quantity * line.UnitPrice;
                }

                await _unitOfWork.SaveChangesAsync();

                // 3. Calculate totals
                order.SubTotal = orderLines.Sum(x => x.TotalPrice);
                order.TotalAmount = order.SubTotal - order.Discount + order.Tax + order.ShippingCost;

                // 4. Save order
                await _orderRepository.AddAsync(order);
                await _unitOfWork.SaveChangesAsync();

                // 5. Add order lines with OrderId
                foreach (var line in orderLines)
                {
                    line.OrderId = order.Id;
                    await _orderLineRepository.AddAsync(line);
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();


                return order;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ========================
        // Create Order From ViewModel
        // ========================

        public async Task<Order> CreateOrderFromViewModelAsync(CreateOrderViewModel viewModel)
        {
            var order = new Order
            {
                Source = viewModel.Source,
                CustomerId = viewModel.CustomerId,
                CashierId = viewModel.CashierId,
                OrderDate = viewModel.OrderDate,
                Discount = viewModel.Discount,
                ShippingCost = viewModel.ShippingCost,
                Tax = viewModel.Tax,
                Notes = viewModel.Notes,
                Status = OrderStatus.Draft,
                PaymentStatus = PaymentStatus.Pending
            };

            var validItems = viewModel.OrderItems
                .Where(x => x.ProductId > 0 && x.Quantity > 0)
                .Select(item => new OrderLine
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.Quantity * item.UnitPrice,
                    ProductNameSnapshot = item.ProductName
                }).ToList();

            return await CreateOrderAsync(order, validItems, viewModel.CashierId);
        }

        // ========================
        // Order Line Operations
        // ========================

        public async Task<bool> RemoveOrderLineAsync(int orderLineId)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var orderLine = await _orderLineRepository.FirstOrDefaultAsync(
                    predicate: ol => ol.Id == orderLineId,
                    include: q => q.Include(ol => ol.Order),
                    asNoTracking: false);

                if (orderLine == null)
                    return false;

                var order = orderLine.Order;
                if (order.Status != OrderStatus.Draft && order.Status != OrderStatus.Pending)
                    throw new Exception($"Cannot modify order with status: {order.Status}");

                // Release reserved stock
                var inventory = await _inventoryRepository.FirstOrDefaultAsync(
                    predicate: i => i.ProductId == orderLine.ProductId,
                    asNoTracking: false);

                if (inventory != null)
                {
                    inventory.ReservedQuantity -= orderLine.Quantity;
                    if (inventory.ReservedQuantity < 0)
                        inventory.ReservedQuantity = 0;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    _inventoryRepository.Update(inventory);
                    await _unitOfWork.SaveChangesAsync();
                }

                 _orderLineRepository.Delete(orderLine);
                await _unitOfWork.SaveChangesAsync();

                await RecalculateOrderTotalAsync(order.Id);
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

      
        // ========================
        // Update Order Status
        // ========================

        public async Task<Order> UpdateOrderStatusAsync(int orderId, OrderStatus status)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await _orderRepository.FirstOrDefaultAsync(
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

                // Handle specific transitions
                if (status == OrderStatus.Confirmed && oldStatus == OrderStatus.Pending)
                {
                    if (order.CashierId.HasValue && order.AppliedCommissionRate > 0)
                    {
                        order.CashierCommission = order.TotalAmount * (order.AppliedCommissionRate / 100);
                        await _commissionService.AddOrderCommissionAsync(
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
                else if (status == OrderStatus.Completed && oldStatus == OrderStatus.Delivered)
                {
                    var invoice = await GenerateInvoiceForOrderAsync(orderId);
                    if (invoice != null)
                    {
                        await _auditLogService.LogAsync(
                            "System", "System", "Generate", "Invoice", invoice.Id.ToString(),
                            $"Invoice {invoice.InvoiceNumber} generated automatically for order {order.OrderNumber}",
                            null, null, "OrderService", "UpdateOrderStatus", true, null);
                    }
                }
                else if (status == OrderStatus.Cancelled && oldStatus != OrderStatus.Cancelled)
                {
                    await ReleaseReservedStockAsync(orderId);
                    if (oldStatus == OrderStatus.Shipped || oldStatus == OrderStatus.Delivered || oldStatus == OrderStatus.Completed)
                        await ReverseSoldQuantitiesAsync(orderId);
                }

                order.Status = status;
                order.UpdatedAt = DateTime.UtcNow;

                _orderRepository.Update(order);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return order;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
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

        // ========================
        // Update Payment Status
        // ========================

        public async Task<Order> UpdatePaymentStatusAsync(int orderId, PaymentStatus paymentStatus, string? paymentMethod = null)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var order = await _orderRepository.FirstOrDefaultAsync(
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
                            await _commissionService.AddOrderCommissionAsync(
                                order.CashierId.Value,
                                order.Id,
                                order.TotalAmount);
                        }
                    }

                    var existingInvoice = await _invoiceRepository.FirstOrDefaultAsync(
                        predicate: i => i.OrderId == orderId,
                        asNoTracking: true);

                    if (existingInvoice == null)
                        await GenerateInvoiceForOrderAsync(orderId);
                }

                order.PaymentStatus = paymentStatus;
                if (!string.IsNullOrEmpty(paymentMethod))
                    order.PaymentMethod = paymentMethod;
                order.UpdatedAt = DateTime.UtcNow;

                _orderRepository.Update(order);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return order;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ========================
        // Submit, Confirm, Cancel
        // ========================

        public async Task<Order> SubmitOrderAsync(int orderId) => await UpdateOrderStatusAsync(orderId, OrderStatus.Pending);
        public async Task<Order> ConfirmOrderAsync(int orderId) => await UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed);

        public async Task<bool> CancelOrderAsync(int orderId, string reason)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var order = await _orderRepository.FirstOrDefaultAsync(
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

                _orderRepository.Update(order);
                await _unitOfWork.SaveChangesAsync();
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
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
                return false;

            order.IsDeleted = true;
            order.DeletedAt = DateTime.UtcNow;
            order.UpdatedAt = DateTime.UtcNow;

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // ========================
        // Invoice Generation
        // ========================

        private async Task<Invoice?> GenerateInvoiceForOrderAsync(int orderId)
        {
            var order = await GetOrderByIdAsync(orderId);
            if (order == null || order.Id == 0)
                return null;

            var existingInvoice = await _invoiceRepository.FirstOrDefaultAsync(
                predicate: i => i.OrderId == orderId,
                asNoTracking: true);

            if (existingInvoice != null && existingInvoice.Id > 0)
                return existingInvoice;

            var orderLines = order.OrderLines;
            if (!orderLines.Any())
                return null;

            var invoiceNumber = await GenerateInvoiceNumberAsync();

            var invoice = new Invoice
            {
                InvoiceNumber = invoiceNumber,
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

            await _invoiceRepository.AddAsync(invoice);
            await _unitOfWork.SaveChangesAsync();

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
                await _invoiceItemRepository.AddAsync(invoiceItem);
            }

            await _unitOfWork.SaveChangesAsync();
            return invoice;
        }

        public async Task<Invoice> GenerateInvoiceFromOrderAsync(int orderId, int? cashierId = null)
        {
            var invoice = await GenerateInvoiceForOrderAsync(orderId);
            if (invoice == null)
                throw new Exception("Failed to generate invoice");
            return invoice;
        }

        // ========================
        // Inventory Helpers
        // ========================

        private async Task ReleaseReservedStockAsync(int orderId)
        {
            var orderLines = await GetOrderLinesAsync(orderId);
            foreach (var line in orderLines)
            {
                var inventory = await _inventoryRepository.FirstOrDefaultAsync(
                    predicate: i => i.ProductId == line.ProductId,
                    asNoTracking: false);
                if (inventory != null)
                {
                    inventory.ReservedQuantity -= line.Quantity;
                    if (inventory.ReservedQuantity < 0)
                        inventory.ReservedQuantity = 0;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    _inventoryRepository.Update(inventory);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task UpdateSoldQuantitiesAsync(int orderId)
        {
            var orderLines = await GetOrderLinesAsync(orderId);
            foreach (var line in orderLines)
            {
                var inventory = await _inventoryRepository.FirstOrDefaultAsync(
                    predicate: i => i.ProductId == line.ProductId,
                    asNoTracking: false);
                if (inventory != null)
                {
                    inventory.SoldQuantity += line.Quantity;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    _inventoryRepository.Update(inventory);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task ReverseSoldQuantitiesAsync(int orderId)
        {
            var orderLines = await GetOrderLinesAsync(orderId);
            foreach (var line in orderLines)
            {
                var inventory = await _inventoryRepository.FirstOrDefaultAsync(
                    predicate: i => i.ProductId == line.ProductId,
                    asNoTracking: false);
                if (inventory != null)
                {
                    inventory.SoldQuantity -= line.Quantity;
                    if (inventory.SoldQuantity < 0)
                        inventory.SoldQuantity = 0;
                    inventory.UpdatedAt = DateTime.UtcNow;
                    UpdateStockStatus(inventory);
                    _inventoryRepository.Update(inventory);
                }
            }
            await _unitOfWork.SaveChangesAsync();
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

        private async Task RecalculateOrderTotalAsync(int orderId)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null) return;

            var items = await GetOrderLinesAsync(orderId);
            order.SubTotal = items.Sum(i => i.TotalPrice);
            order.TotalAmount = order.SubTotal - order.Discount + order.Tax + order.ShippingCost;

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Generate Numbers
        // ========================

        private async Task<string> GenerateOrderNumberAsync()
        {
            var lastOrders = await _orderRepository.GetAllAsync(orderBy: q => q.OrderByDescending(o => o.Id), asNoTracking: true);
            var lastOrder = lastOrders.FirstOrDefault();

            if (lastOrder == null || string.IsNullOrEmpty(lastOrder.OrderNumber))
                return $"ORD-{DateTime.Now:yyyyMMdd}-0001";

            var parts = lastOrder.OrderNumber.Split('-');
            if (parts.Length == 3 && parts[1] == DateTime.Now.ToString("yyyyMMdd"))
            {
                if (int.TryParse(parts[2], out int num))
                    return $"ORD-{DateTime.Now:yyyyMMdd}-{(num + 1):D4}";
            }

            return $"ORD-{DateTime.Now:yyyyMMdd}-0001";
        }

        private async Task<string> GenerateInvoiceNumberAsync()
        {
            var lastInvoices = await _invoiceRepository.GetAllAsync(orderBy: q => q.OrderByDescending(i => i.Id), asNoTracking: true);
            var lastInvoice = lastInvoices.FirstOrDefault();

            if (lastInvoice == null || string.IsNullOrEmpty(lastInvoice.InvoiceNumber))
                return $"INV-{DateTime.Now:yyyyMMdd}-0001";

            var parts = lastInvoice.InvoiceNumber.Split('-');
            if (parts.Length == 3 && parts[1] == DateTime.Now.ToString("yyyyMMdd"))
            {
                if (int.TryParse(parts[2], out int num))
                    return $"INV-{DateTime.Now:yyyyMMdd}-{(num + 1):D4}";
            }

            return $"INV-{DateTime.Now:yyyyMMdd}-0001";
        }

        // ========================
        // Statistics
        // ========================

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

        // ========================
        // Export
        // ========================

        public async Task<byte[]> ExportOrdersToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var orders = await GetAllOrdersAsync(fromDate, toDate);
            var csv = new StringBuilder();
            csv.AppendLine("Order Number,Date,Source,Customer,Status,Payment Status,Payment Method,Subtotal,Discount,Tax,Shipping,Total,Cashier,Commission");

            foreach (var order in orders)
            {
                csv.AppendLine($"\"{order.OrderNumber}\",\"{order.OrderDate:yyyy-MM-dd HH:mm}\",\"{order.Source}\",\"{order.Customer?.FullName ?? "Walk-in"}\",\"{order.Status}\",\"{order.PaymentStatus}\",\"{order.PaymentMethod}\",{order.SubTotal},{order.Discount},{order.Tax},{order.ShippingCost},{order.TotalAmount},\"{order.Cashier?.FullName ?? "N/A"}\",{order.CashierCommission}");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }


    }
}