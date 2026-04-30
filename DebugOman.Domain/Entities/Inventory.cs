namespace DebugOman.Domain.Entities
{
    public class Inventory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue)]
        public int ReservedQuantity { get; set; }

        [Range(0, int.MaxValue)]
        public int SoldQuantity { get; set; }

        [Range(0, int.MaxValue)]
        public int MinimumStockThreshold { get; set; }

        public StockStatus StockStatus { get; set; } = StockStatus.OutOfStock;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [NotMapped]
        public int AvailableQuantity => Quantity - ReservedQuantity;

        [NotMapped]
        public bool IsLowStock => AvailableQuantity <= MinimumStockThreshold && AvailableQuantity > 0;

        [NotMapped]
        public bool IsOutOfStock => AvailableQuantity <= 0;

        public void UpdateStockStatus()
        {
            if (IsOutOfStock)
                StockStatus = StockStatus.OutOfStock;
            else if (IsLowStock)
                StockStatus = StockStatus.LowStock;
            else
                StockStatus = StockStatus.InStock;
        }
    }

    public class InventoryMovement
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        [MaxLength(50)]
        public string MovementType { get; set; } = string.Empty; // stock_update, adjustment, restock, etc.

        [MaxLength(100)]
        public string Reference { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Reason { get; set; }

        [Required]
        public DateTime MovementDate { get; set; }

        [MaxLength(100)]
        public string? CreatedBy { get; set; }
    }

    public class InventoryReservation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        [MaxLength(100)]
        public string Reference { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Action { get; set; } = string.Empty;

        public DateTime ReservationDate { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool IsExpired => ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;

        public bool IsReleased { get; set; }

        public DateTime? ReleasedAt { get; set; }
    }

    public class InventorySale
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        [MaxLength(100)]
        public string OrderReference { get; set; } = string.Empty;

        public DateTime SaleDate { get; set; }
    }
}