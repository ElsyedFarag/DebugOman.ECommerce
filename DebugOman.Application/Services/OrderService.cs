using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<OrderLine> _orderItemRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Employee> _employeeRepository;
        private readonly IRepository<Invoice> _invoiceRepository;
        private readonly IRepository<InvoiceItem> _invoiceItemRepository;
        private readonly IInvoiceService _invoiceService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditLogService _auditLogService;

        public OrderService(
            IRepository<Order> orderRepository,
            IRepository<OrderLine> orderItemRepository,
            IRepository<Product> productRepository,
            IRepository<Employee> employeeRepository,
            IRepository<Invoice> invoiceRepository,
            IRepository<InvoiceItem> invoiceItemRepository,
            IInvoiceService invoiceService,
            IUnitOfWork unitOfWork,
            IAuditLogService auditLogService)
        {
            _orderRepository = orderRepository;
            _orderItemRepository = orderItemRepository;
            _productRepository = productRepository;
            _employeeRepository = employeeRepository;
            _invoiceRepository = invoiceRepository;
            _invoiceItemRepository = invoiceItemRepository;
            _invoiceService = invoiceService;
            _unitOfWork = unitOfWork;
            _auditLogService = auditLogService;
        }

        // ========================
        // Order CRUD
        // ========================

        public async Task<Order> GetOrderByIdAsync(int id)
        {
            return await _orderRepository.FirstOrDefaultAsync(
                predicate: o => o.Id == id,
                include: q => q
                    .Include(o => o.Customer)
                    .Include(o => o.Cashier)
                    .Include(o => o.OrderLines)
                    .ThenInclude(oi => oi.Product),
                asNoTracking: true) ?? new Order();
        }

        public async Task<IEnumerable<Order>> GetAllOrdersAsync(DateTime? fromDate = null, DateTime? toDate = null, OrderStatus? status = null)
        {
            var query = await _orderRepository.GetAllAsync(
                predicate: o => true,
                include: q => q
                    .Include(o => o.Customer)
                    .Include(o => o.Cashier)
                    .Include(o => o.OrderLines),
                orderBy: q => q.OrderByDescending(o => o.OrderDate),
                asNoTracking: true);

            if (fromDate.HasValue)
                query = query.Where(o => o.OrderDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(o => o.OrderDate.Date <= toDate.Value.Date);
            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            return query;
        }

        public async Task<Order> CreateOrderAsync(Order order, List<OrderLine> orderItems, int? cashierId = null)
        {

            try
            {
                // Generate order number
                order.OrderNumber = await GenerateOrderNumberAsync();
                order.OrderDate = DateTime.UtcNow;
                order.CreatedAt = DateTime.UtcNow;
                order.Status = OrderStatus.Pending;

                // Set cashier if provided
                if (cashierId.HasValue)
                {
                    order.CashierId = cashierId;
                }

                // Calculate totals
                order.SubTotal = orderItems.Sum(oi => oi.TotalPrice);
                order.TotalAmount = order.SubTotal - order.Discount + order.Tax + order.ShippingCost;

                // Validate stock and create snapshots
                foreach (var item in orderItems)
                {
                    var product = await _productRepository.GetByIdAsync(item.ProductId);
                    if (product == null)
                        throw new Exception($"Product with ID {item.ProductId} not found");

                    if (product.q < item.Quantity)
                        throw new Exception($"Insufficient stock for product: {product.Name}. Available: {product.StockQuantity}");

                    // Create snapshot
                    item.ProductNameSnapshot = product.Name;
                    item.UnitPrice = product.Price;
                    item.TotalPrice = item.Quantity * product.Price;

                    // Update stock
                    product.StockQuantity -= item.Quantity;
                    _productRepository.Update(product);
                }

                // Save order first
                await _orderRepository.AddAsync(order);
                await _unitOfWork.SaveChangesAsync();

                // Add order items with OrderId
                foreach (var item in orderItems)
                {
                    item.OrderId = order.Id;
                    await _orderItemRepository.AddAsync(item);
                }

                await _unitOfWork.SaveChangesAsync();

                return order;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<Order> UpdateOrderAsync(Order order)
        {
            var existing = await _orderRepository.GetByIdAsync(order.Id);
            if (existing == null)
                throw new Exception("Order not found");

            // Update only allowed fields
            existing.CustomerId = order.CustomerId;
            existing.Status = order.Status;
            existing.PaymentStatus = order.PaymentStatus;
            existing.Notes = order.Notes;
            existing.UpdatedAt = DateTime.UtcNow;

            // Update shipping and delivery dates based on status
            if (order.Status == OrderStatus.Shipped && existing.Status != OrderStatus.Shipped)
                existing.ShippedDate = DateTime.UtcNow;

            if (order.Status == OrderStatus.Delivered && existing.Status != OrderStatus.Delivered)
                existing.DeliveredDate = DateTime.UtcNow;

            _orderRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return existing;
        }

        public async Task<Order> UpdateOrderStatusAsync(int orderId, OrderStatus status)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            if (status == OrderStatus.Shipped)
                order.ShippedDate = DateTime.UtcNow;
            if (status == OrderStatus.Delivered)
                order.DeliveredDate = DateTime.UtcNow;

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task<bool> CancelOrderAsync(int orderId, string reason)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
                return false;

            order.Status = OrderStatus.Cancelled;
            order.Notes = string.IsNullOrEmpty(order.Notes) ? reason : $"{order.Notes}\nCancelled: {reason}";
            order.UpdatedAt = DateTime.UtcNow;

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteOrderAsync(int id)
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
                return false;

            _orderRepository.Delete(order);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        // ========================
        // Order Items
        // ========================

        public async Task<OrderLine> AddOrderItemAsync(OrderLine orderItem)
        {
            var product = await _productRepository.GetByIdAsync(orderItem.ProductId);
            if (product == null)
                throw new Exception("Product not found");

            orderItem.ProductNameSnapshot = product.Name;
            orderItem.UnitPrice = product.Price;
            orderItem.TotalPrice = orderItem.Quantity * product.Price;

            await _orderItemRepository.AddAsync(orderItem);
            await _unitOfWork.SaveChangesAsync();

            // Update order total
            await RecalculateOrderTotalAsync(orderItem.OrderId);

            return orderItem;
        }

        public async Task<OrderLine> UpdateOrderItemAsync(OrderLine orderItem)
        {
            var existing = await _orderItemRepository.GetByIdAsync(orderItem.Id);
            if (existing == null)
                throw new Exception("Order item not found");

            existing.Quantity = orderItem.Quantity;
            existing.TotalPrice = existing.UnitPrice * orderItem.Quantity;

            _orderItemRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();

            // Update order total
            await RecalculateOrderTotalAsync(existing.OrderId);

            return existing;
        }

        public async Task<bool> RemoveOrderItemAsync(int orderItemId)
        {
            var orderItem = await _orderItemRepository.GetByIdAsync(orderItemId);
            if (orderItem == null)
                return false;

            var orderId = orderItem.OrderId;
            _orderItemRepository.Delete(orderItem);
            await _unitOfWork.SaveChangesAsync();

            // Update order total
            await RecalculateOrderTotalAsync(orderId);

            return true;
        }

        public async Task<IEnumerable<OrderLine>> GetOrderItemsAsync(int orderId)
        {
            return await _orderItemRepository.GetAllAsync(
                predicate: oi => oi.OrderId == orderId,
                include: q => q.Include(oi => oi.Product),
                orderBy: q => q.OrderBy(oi => oi.Id),
                asNoTracking: true);
        }

        private async Task RecalculateOrderTotalAsync(int orderId)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null) return;

            var items = await GetOrderItemsAsync(orderId);
            order.SubTotal = items.Sum(i => i.TotalPrice);
            order.TotalAmount = order.SubTotal - order.Discount + order.Tax + order.ShippingCost;

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Invoice Generation
        // ========================

        public async Task<Invoice> GenerateInvoiceFromOrderAsync(int orderId, int? cashierId = null)
        {
            var order = await GetOrderByIdAsync(orderId);
            if (order == null || order.Id == 0)
                throw new Exception("Order not found");

            // Check if invoice already exists
            var existingInvoice = await _invoiceRepository.FirstOrDefaultAsync(
                predicate: i => i.OrderId == orderId,
                asNoTracking: true);

            if (existingInvoice != null && existingInvoice.Id > 0)
                throw new Exception("Invoice already exists for this order");

            var orderItems = await GetOrderItemsAsync(orderId);

            var invoice = new Invoice
            {
                InvoiceNumber = await GenerateInvoiceNumberAsync(),
                OrderId = orderId,
                CustomerId = order.CustomerId,
                CashierId = cashierId ?? order.CashierId,
                InvoiceDate = DateTime.UtcNow,
                Status = InvoiceStatus.Issued,
                PaymentStatus = PaymentStatus.Pending,
                SubTotal = order.SubTotal,
                Discount = order.Discount,
                Tax = order.Tax,
                ShippingCost = order.ShippingCost,
                TotalAmount = order.TotalAmount,
                PaidAmount = 0,
                Notes = order.Notes,
                CreatedAt = DateTime.UtcNow
            };

            await _invoiceRepository.AddAsync(invoice);
            await _unitOfWork.SaveChangesAsync();

            // Create invoice items from order items
            foreach (var orderItem in orderItems)
            {
                var invoiceItem = new InvoiceItem
                {
                    InvoiceId = invoice.Id,
                    ProductId = orderItem.ProductId,
                    ProductNameSnapshot = orderItem.ProductNameSnapshot ?? orderItem.Product.Name,
                    Quantity = orderItem.Quantity,
                    UnitPrice = orderItem.UnitPrice,
                    TotalPrice = orderItem.TotalPrice
                };
                await _invoiceItemRepository.AddAsync(invoiceItem);
            }

            await _unitOfWork.SaveChangesAsync();

            return invoice;
        }

        private async Task<string> GenerateInvoiceNumberAsync()
        {
            var lastInvoice = await _invoiceRepository.GetAllAsync(
                orderBy: q => q.OrderByDescending(i => i.Id),
                asNoTracking: true);

            var lastNumber = lastInvoice.FirstOrDefault()?.InvoiceNumber;

            if (string.IsNullOrEmpty(lastNumber))
                return $"INV-{DateTime.Now:yyyyMMdd}-0001";

            var parts = lastNumber.Split('-');
            if (parts.Length == 3 && parts[1] == DateTime.Now.ToString("yyyyMMdd"))
            {
                var num = int.Parse(parts[2]) + 1;
                return $"INV-{DateTime.Now:yyyyMMdd}-{num:D4}";
            }

            return $"INV-{DateTime.Now:yyyyMMdd}-0001";
        }

        // ========================
        // Statistics
        // ========================

        public async Task<decimal> GetTotalSalesAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var orders = await GetAllOrdersAsync(fromDate, toDate);
            return orders.Where(o => o.Status == OrderStatus.Completed || o.Status == OrderStatus.Delivered)
                         .Sum(o => o.TotalAmount);
        }

        public async Task<int> GetOrdersCountAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var orders = await GetAllOrdersAsync(fromDate, toDate);
            return orders.Count();
        }

        public async Task<Dictionary<string, int>> GetOrdersByStatusAsync()
        {
            var orders = await GetAllOrdersAsync();
            return orders
                .GroupBy(o => o.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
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
            csv.AppendLine("Order Number,Date,Customer,Status,Payment Status,Subtotal,Discount,Tax,Shipping,Total,Cashier");

            foreach (var order in orders)
            {
                csv.AppendLine($"\"{order.OrderNumber}\",\"{order.OrderDate:yyyy-MM-dd HH:mm}\",\"{order.Customer?.FullName ?? "Walk-in"}\",\"{order.Status}\",\"{order.PaymentStatus}\",{order.SubTotal},{order.Discount},{order.Tax},{order.ShippingCost},{order.TotalAmount},\"{order.Cashier?.FullName ?? "N/A"}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        // ========================
        // Private Helpers
        // ========================

        private async Task<string> GenerateOrderNumberAsync()
        {
            var lastOrder = await _orderRepository.GetAllAsync(
                orderBy: q => q.OrderByDescending(o => o.Id),
                asNoTracking: true);

            var lastNumber = lastOrder.FirstOrDefault()?.OrderNumber;

            if (string.IsNullOrEmpty(lastNumber))
                return $"ORD-{DateTime.Now:yyyyMMdd}-0001";

            var parts = lastNumber.Split('-');
            if (parts.Length == 3 && parts[1] == DateTime.Now.ToString("yyyyMMdd"))
            {
                var num = int.Parse(parts[2]) + 1;
                return $"ORD-{DateTime.Now:yyyyMMdd}-{num:D4}";
            }

            return $"ORD-{DateTime.Now:yyyyMMdd}-0001";
        }
    }
}