using DebugOman.Application.DTOs.Inventory;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Inventory
{
    public class InventoryListViewModel
    {
        public IEnumerable<DebugOman.Domain.Entities.Inventory> Inventories { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public InventorySummaryDto? Summary { get; set; }
        public string? SearchTerm { get; set; }
        public StockStatus? SelectedStatus { get; set; }
        public int? SelectedCategoryId { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }

    public class InventoryDetailsViewModel
    {
        public DebugOman.Domain.Entities.Inventory? Inventory { get; set; }
        public Product? Product { get; set; }
        public IEnumerable<InventoryMovementDto> RecentMovements { get; set; } = new List<InventoryMovementDto>();
    }

    public class InventoryEditViewModel
    {
        public int ProductId { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Quantity must be greater than or equal to 0")]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Minimum stock threshold must be greater than or equal to 0")]
        public int MinimumStockThreshold { get; set; }

        // Display only properties
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
        public string? ProductBrand { get; set; }
        public string? ProductCategory { get; set; }
        public int ReservedQuantity { get; set; }
        public int SoldQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public StockStatus StockStatus { get; set; }
    }
    public class InventoryCreateViewModel
    {
        [Required(ErrorMessage = "Please select a product")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid product")]
        public int ProductId { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Quantity must be greater than or equal to 0")]
        public int Quantity { get; set; } = 0;

        [Range(0, int.MaxValue, ErrorMessage = "Minimum stock threshold must be greater than or equal to 0")]
        public int MinimumStockThreshold { get; set; } = 5;
    }

    public class StockAdjustmentViewModel
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public int CurrentQuantity { get; set; }
        public int AvailableQuantity { get; set; }

        [Required(ErrorMessage = "Adjustment quantity is required")]
        public int AdjustmentQuantity { get; set; }

        [Required(ErrorMessage = "Reason is required")]
        [MaxLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string Reason { get; set; } = string.Empty;
    }

    public class InventoryReportsViewModel
    {
        public IEnumerable<DebugOman.Domain.Entities.Inventory> LowStockProducts { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public IEnumerable<DebugOman.Domain.Entities.Inventory> OutOfStockProducts { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public IEnumerable<DebugOman.Domain.Entities.Inventory> OverStockedProducts { get; set; } = new List<DebugOman.Domain.Entities.Inventory>();
        public InventorySummaryDto? Summary { get; set; }
    }

    public class BulkInventoryUpdateViewModel
    {
        public string UpdateType { get; set; } = string.Empty;
        public Dictionary<int, int>? StockUpdates { get; set; }
        public Dictionary<int, int>? ThresholdUpdates { get; set; }
        public Dictionary<int, int>? Adjustments { get; set; }
        public string? AdjustmentReason { get; set; }
    }
}