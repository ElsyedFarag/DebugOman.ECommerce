using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class CommissionTransaction
    {
        [Key]
        public int Id { get; set; }

        // Employee (Cashier)
        public int EmployeeId { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public virtual Employee? Employee { get; set; }

        // Order reference
        public int OrderId { get; set; }
        [ForeignKey(nameof(OrderId))]
        public virtual Order? Order { get; set; }

        // Commission details
        [Column(TypeName = "decimal(18,2)")]
        public decimal OrderAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal CommissionRate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CommissionAmount { get; set; }

        [MaxLength(50)]
        public string? CommissionType { get; set; } // Percentage, Fixed, etc.

        [MaxLength(500)]
        public string? Notes { get; set; }

        // Status
        public bool IsPaid { get; set; } = false;
        public DateTime? PaidDate { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Payment reference
        [MaxLength(100)]
        public string? PaymentReference { get; set; }
    }
}