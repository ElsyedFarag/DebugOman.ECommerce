using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Web.Areas.Admin.ViewModels.Orders;

namespace DebugOman.Application.Interfaces
{
    public interface IOrderService
    {
        Task<Order?> GetOrderByIdAsync(int id);
        Task<IEnumerable<Order>> GetAllOrdersAsync(DateTime? fromDate = null, DateTime? toDate = null, OrderStatus? status = null);
        Task<IEnumerable<OrderLine>> GetOrderLinesAsync(int orderId);

        // Create Order - يقبل Order و OrderLines كمعاملات منفصلة
        Task<Order> CreateOrderAsync(Order order, List<OrderLine> orderLines, int? cashierId = null);

        // Create Order من ViewModel
        Task<Order> CreateOrderFromViewModelAsync(CreateOrderViewModel viewModel);

        Task<Order> UpdateOrderStatusAsync(int orderId, OrderStatus status);
        Task<Order> UpdatePaymentStatusAsync(int orderId, PaymentStatus paymentStatus, string? paymentMethod = null);
        Task<Order> SubmitOrderAsync(int orderId);
        Task<Order> ConfirmOrderAsync(int orderId);
        Task<bool> CancelOrderAsync(int orderId, string reason);
        Task<bool> DeleteOrderAsync(int id);

        // Order Line Operations
        Task<bool> RemoveOrderLineAsync(int orderLineId);

        // Invoice
        Task<Invoice> GenerateInvoiceFromOrderAsync(int orderId, int? cashierId = null);

        // Statistics
        Task<decimal> GetTotalSalesAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<int> GetOrdersCountAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetOrdersByStatusAsync();
        Task<Dictionary<string, decimal>> GetDailySalesAsync(int days = 30);

        // Export
        Task<byte[]> ExportOrdersToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
    }
}