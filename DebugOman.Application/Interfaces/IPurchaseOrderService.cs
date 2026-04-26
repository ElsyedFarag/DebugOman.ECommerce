using DebugOman.Application.DTOs;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IPurchaseOrderService
    {
        // Basic CRUD
        Task<PurchaseOrder> GetByIdAsync(int id);
        Task<IEnumerable<PurchaseOrder>> GetAllAsync();
        Task<PurchaseOrder> CreateAsync(PurchaseOrder order);
        Task UpdateAsync(PurchaseOrder order);
        Task DeleteAsync(int id);

        // Query Operations
        Task<IEnumerable<PurchaseOrder>> GetOrdersBySupplierAsync(int supplierId);
        Task<IEnumerable<PurchaseOrder>> GetOrdersByStatusAsync(PurchaseOrderStatus status);
        Task<IEnumerable<PurchaseOrder>> GetPendingOrdersAsync();
        Task<PurchaseOrder?> GetOrderWithDetailsAsync(int id);
        Task<IEnumerable<PurchaseOrder>> SearchOrdersAsync(string searchTerm, DateTime? fromDate, DateTime? toDate);

        // Order Management
        Task<PurchaseOrder> SubmitOrderAsync(int orderId);
        Task<PurchaseOrder> CancelOrderAsync(int orderId, string reason);
        Task<PurchaseOrder> UpdateOrderStatusAsync(int orderId, PurchaseOrderStatus status);

        // Receiving Goods
        Task<GoodsReceiveNote> ReceiveGoodsAsync(int orderId, List<ReceiveItemDto> items, string receivedBy);
        Task<GoodsReceiveNote> GetReceiveNoteByIdAsync(int receiveNoteId);
        Task<IEnumerable<GoodsReceiveNote>> GetReceiveNotesByOrderAsync(int orderId);

        // Returns
        Task<PurchaseReturn> ReturnGoodsAsync(int orderId, List<ReturnItemDto> items, string reason);
        Task<PurchaseReturn> GetReturnByIdAsync(int returnId);
        Task<IEnumerable<PurchaseReturn>> GetReturnsByOrderAsync(int orderId);

        // Validation
        Task<bool> IsPONumberUniqueAsync(string poNumber, int? excludeId = null);
        Task<bool> CanReceiveGoodsAsync(int orderId);
        Task<bool> CanReturnGoodsAsync(int orderId, int productId, int quantity);

        // Reports & Statistics
        Task<decimal> GetTotalPurchaseValueAsync(DateTime? fromDate, DateTime? toDate);
        Task<Dictionary<string, int>> GetOrderStatusStatisticsAsync();
        Task<Dictionary<int, int>> GetMonthlyOrderCountAsync(int year);
    }
}
