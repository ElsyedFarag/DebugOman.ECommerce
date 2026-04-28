using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Web.Areas.Admin.ViewModels.Orders;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Application.Interfaces
{
    public interface IOrderService
    {
        Task<OrderDetailsViewModel?> GetOrderByIdAsync(int id);
        Task<IEnumerable<OrderDetailsViewModel>> GetAllOrdersAsync(DateTime? fromDate = null, DateTime? toDate = null, OrderStatus? status = null);
        Task<List<SelectListItem>> GetOrdersSelectListAsync();
        Task<OrderDetailsViewModel> CreateOrderAsync(CreateOrderViewModel model); 
        Task<OrderDetailsViewModel> UpdateOrderAsync(EditOrderViewModel model);
        Task<OrderDetailsViewModel> UpdateOrderStatusAsync(int orderId, OrderStatus status);
        Task<OrderDetailsViewModel> UpdatePaymentStatusAsync(int orderId, PaymentStatus paymentStatus, string? paymentMethod = null);
        Task<OrderDetailsViewModel> SubmitOrderAsync(int orderId);
        Task<OrderDetailsViewModel> ConfirmOrderAsync(int orderId);
        Task<bool> CancelOrderAsync(int orderId, string reason);
        Task<bool> DeleteOrderAsync(int id);
        Task<string> GenerateOrderNumberAsync();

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