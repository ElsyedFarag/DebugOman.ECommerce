using DebugOman.Application.DTOs;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IPurchaseReturnService
    {
        // Basic CRUD
        Task<PurchaseReturn> GetByIdAsync(int id);
        Task<IEnumerable<PurchaseReturn>> GetAllAsync();
        Task<PurchaseReturn> CreateReturnAsync(int purchaseOrderId, List<ReturnItemDto> items, string reason);
        Task UpdateReturnAsync(PurchaseReturn purchaseReturn);
        Task DeleteReturnAsync(int id);

        // Query Operations
        Task<IEnumerable<PurchaseReturn>> GetReturnsByOrderAsync(int purchaseOrderId);
        Task<IEnumerable<PurchaseReturn>> GetReturnsByDateRangeAsync(DateTime fromDate, DateTime toDate);
        Task<IEnumerable<PurchaseReturn>> GetReturnsBySupplierAsync(int supplierId);
        Task<PurchaseReturn?> GetReturnWithDetailsAsync(int id);

        // Validation
        Task<bool> CanReturnGoodsAsync(int purchaseOrderId, int productId, int quantity);
        Task<decimal> GetAvailableReturnQuantityAsync(int purchaseOrderId, int productId);
        Task<bool> IsReturnWithinLimitAsync(int purchaseOrderId, DateTime returnDate);

        // Reports & Statistics
        Task<decimal> GetTotalReturnValueAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetReturnValueBySupplierAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetReturnReasonsStatisticsAsync();
        Task<Dictionary<int, int>> GetMonthlyReturnsCountAsync(int year);

        // Approval Workflow
        Task<PurchaseReturn> ApproveReturnAsync(int returnId, string approvedBy);
        Task<PurchaseReturn> RejectReturnAsync(int returnId, string rejectionReason);
        Task<PurchaseReturn> ProcessReturnAsync(int returnId, string processedBy);

        // Export
        Task<byte[]> ExportReturnsToExcelAsync(DateTime? fromDate = null, DateTime? toDate = null);
    }
}