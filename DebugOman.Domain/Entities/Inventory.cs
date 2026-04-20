using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class Inventory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product Product { get; set; }


        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue)]
        public int ReservedQuantity { get; set; } // In cart / pending orders

        [Range(0, int.MaxValue)]
        public int SoldQuantity { get; set; } // Successfully sold


        [NotMapped]
        public int AvailableQuantity =>
            Quantity - ReservedQuantity;

        [NotMapped]
        public bool IsInStock =>
            AvailableQuantity > 0;

        [NotMapped]
        public bool IsLowStock =>
            AvailableQuantity <= MinimumStockThreshold;


        [Range(0, int.MaxValue)]
        public int MinimumStockThreshold { get; set; }

        [EnumDataType(typeof(StockStatus))]
        public StockStatus StockStatus { get; set; }


        [Required]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}