using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using DebugOman.Domain.Enums;

namespace DebugOman.Domain.Entities
{
    public class GoodsReceiveNote
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PurchaseOrderId { get; set; }

        [ForeignKey(nameof(PurchaseOrderId))]
        public virtual PurchaseOrder PurchaseOrder { get; set; }

        [Required]
        public DateTime ReceiveDate { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(100)]
        public string ReceivedBy { get; set; }

        [Required]
        public GoodsReceiveStatus Status { get; set; } = GoodsReceiveStatus.Draft;

        // Navigation Properties
        public virtual ICollection<GoodsReceiveLine> GoodsReceiveLines { get; set; } = new List<GoodsReceiveLine>();
    }
}
