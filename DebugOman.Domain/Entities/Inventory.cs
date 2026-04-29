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

}