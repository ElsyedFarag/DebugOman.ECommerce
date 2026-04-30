using DebugOman.Domain.Enums;


namespace DebugOman.Application.DTOs.Inventory
{
    public class InventorySummaryDto
    {
        public int TotalProducts { get; set; }
        public int TotalQuantity { get; set; }
        public int TotalReservedQuantity { get; set; }
        public int TotalSoldQuantity { get; set; }
        public int TotalAvailableQuantity { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int InStockCount { get; set; }
        public decimal TotalValue { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    public class InventoryMovementDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string MovementType { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTime MovementDate { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class StockAvailabilityDto
    {
        public bool IsAvailable { get; set; }
        public int AvailableQuantity { get; set; }
        public int RequestedQuantity { get; set; }
        public int ShortageQuantity { get; set; }
        public StockStatus StockStatus { get; set; }
        public int MinimumStockThreshold { get; set; }
    }

    public class InventoryReportFilter
    {
        public StockStatus? StockStatus { get; set; }
        public int? CategoryId { get; set; }
        public int? BrandId { get; set; }
        public int? MinStock { get; set; }
        public int? MaxStock { get; set; }
    }
}
