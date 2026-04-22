using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IOrderService
    {
        // Order CRUD
        Task<Order> GetOrderByIdAsync(int id);
        Task<IEnumerable<Order>> GetAllOrdersAsync(DateTime? fromDate = null, DateTime? toDate = null, OrderStatus? status = null);
        Task<Order> CreateOrderAsync(Order order, List<OrderLine> orderItems, int? cashierId = null);
        Task<Order> UpdateOrderAsync(Order order);
        Task<Order> UpdateOrderStatusAsync(int orderId, OrderStatus status);
        Task<bool> CancelOrderAsync(int orderId, string reason);
        Task<bool> DeleteOrderAsync(int id);

        // Order Items
        Task<OrderLine> AddOrderItemAsync(OrderLine orderItem);
        Task<OrderLine> UpdateOrderItemAsync(OrderLine orderItem);
        Task<bool> RemoveOrderItemAsync(int orderItemId);
        Task<IEnumerable<OrderLine>> GetOrderItemsAsync(int orderId);

        // Invoice Generation
        Task<Invoice> GenerateInvoiceFromOrderAsync(int orderId, int? cashierId = null);

        // Statistics
        Task<decimal> GetTotalSalesAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<int> GetOrdersCountAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetOrdersByStatusAsync();
        Task<Dictionary<string, decimal>> GetDailySalesAsync(int days = 30);

        // Export
        Task<byte[]> ExportOrdersToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);

        public Task<string> GenerateOrderNumberAsync();
    }
}