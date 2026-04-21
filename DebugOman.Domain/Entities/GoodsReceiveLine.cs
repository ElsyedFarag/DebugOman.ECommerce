using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class GoodsReceiveLine
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int GoodsReceiveNoteId { get; set; }

        [ForeignKey(nameof(GoodsReceiveNoteId))]
        public virtual GoodsReceiveNote GoodsReceiveNote { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product Product { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitCost { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalCost { get; set; }
    }
}
