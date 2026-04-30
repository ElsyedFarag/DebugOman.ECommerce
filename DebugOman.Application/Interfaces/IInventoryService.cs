using DebugOman.Application.DTOs.Inventory;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface IInventoryService
    {
        // عمليات القراءة الأساسية
        Task<Inventory?> GetByProductIdAsync(int productId);
        Task<Inventory?> GetByIdAsync(int id);
        Task<IEnumerable<Inventory>> GetAllInventoriesAsync();
        Task<IEnumerable<Inventory>> GetInventoriesByStatusAsync(StockStatus status);

        // عمليات إدارة المخزون
        Task<Inventory> CreateOrUpdateInventoryAsync(int productId, int quantity, int minimumStockThreshold = 5);
        Task<bool> UpdateStockAsync(int productId, int quantity);
        Task<bool> AdjustStockAsync(int productId, int adjustmentQuantity, string reason);
        Task<bool> SetMinimumStockThresholdAsync(int productId, int threshold);
        Task<bool> UpdateFullStockAsync(int productId, int quantity, int reservedQuantity, int minimumStockThreshold);
        // عمليات الحجز والمبيعات
        Task<bool> ReserveStockAsync(int productId, int quantity, string reference);
        Task<bool> ReleaseReservedStockAsync(int productId, int quantity, string reference);
        Task<bool> ConfirmSaleAsync(int productId, int quantity, string orderReference);
        Task<bool> CancelReservationAsync(int productId, int quantity, string reference);

        // عمليات التحديث الجماعي
        Task<bool> BulkUpdateStockAsync(Dictionary<int, int> stockUpdates);
        Task<bool> BulkUpdateThresholdsAsync(Dictionary<int, int> thresholdUpdates);
        Task<bool> BulkAdjustStockAsync(Dictionary<int, int> adjustments, string reason);

        // تقارير المخزون
        Task<IEnumerable<Inventory>> GetLowStockProductsAsync(int? threshold = null);
        Task<IEnumerable<Inventory>> GetOutOfStockProductsAsync();
        Task<IEnumerable<Inventory>> GetOverStockedProductsAsync(int overstockThreshold = 100);
        Task<InventorySummaryDto> GetInventorySummaryAsync();
        Task<IEnumerable<InventoryMovementDto>> GetInventoryMovementHistoryAsync(int productId, DateTime? startDate = null, DateTime? endDate = null);

        // عمليات التحقق
        Task<bool> ValidateStockAvailabilityAsync(int productId, int requestedQuantity);
        Task<StockAvailabilityDto> CheckStockAvailabilityAsync(int productId, int requestedQuantity);

        // عمليات الصيانة
        Task<bool> RecalculateInventoryAsync(int productId);
        Task<bool> SyncInventoryWithSupplierAsync(int productId);
        Task<bool> GenerateReorderSuggestionsAsync();

        // عمليات التصدير
        Task<byte[]> ExportInventoryReportAsync(InventoryReportFilter filter);
        Task<byte[]> ExportLowStockReportAsync();
    }
}