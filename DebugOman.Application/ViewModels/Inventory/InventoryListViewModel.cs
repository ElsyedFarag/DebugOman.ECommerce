using DebugOman.Application.DTOs.Inventory;
using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Inventory
{
    public class InventoryListViewModel
    {
        public IEnumerable<DebugOman.Domain.Entities.Inventory> Inventories { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public InventorySummaryDto Summary { get; set; } = new InventorySummaryDto();
        public string? SearchTerm { get; set; }
        public StockStatus? SelectedStatus { get; set; }
        public int? SelectedCategoryId { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }

    public class InventoryDetailsViewModel
    {
        public DebugOman.Domain.Entities.Inventory Inventory { get; set; } = new();
        public DebugOman.Domain.Entities.Product? Product { get; set; }
        public IEnumerable<InventoryMovementDto> RecentMovements { get; set; } = new List<InventoryMovementDto>();
    }

    public class InventoryEditViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue)]
        public int MinimumStockThreshold { get; set; } = 5;

        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
    }

    public class StockAdjustmentViewModel
    {
        [Required]
        public int ProductId { get; set; }

        public string? ProductName { get; set; }

        public int CurrentQuantity { get; set; }

        public int AvailableQuantity { get; set; }

        [Required]
        public int AdjustmentQuantity { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    public class InventoryReportsViewModel
    {
        public IEnumerable<DebugOman.Domain.Entities.Inventory> LowStockProducts { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public IEnumerable<DebugOman.Domain.Entities.Inventory> OutOfStockProducts { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public IEnumerable<DebugOman.Domain.Entities.Inventory> OverStockedProducts { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public InventorySummaryDto Summary { get; set; } = new InventorySummaryDto();
    }

    public class BulkInventoryUpdateViewModel
    {
        [Required]
        public string UpdateType { get; set; } = "stock"; // stock, threshold, adjustment

        public Dictionary<int, int>? StockUpdates { get; set; }
        public Dictionary<int, int>? ThresholdUpdates { get; set; }
        public Dictionary<int, int>? Adjustments { get; set; }
        public string? AdjustmentReason { get; set; }
    }
}