using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string OrderNumber { get; set; } = string.Empty;

        // POS / Online
        [Required]
        public OrderSource Source { get; set; } = OrderSource.Online;

        // Customer (nullable for POS orders)
        public int? CustomerId { get; set; }
        public virtual Customer? Customer { get; set; }

        // Cashier / Employee
        public int? CashierId { get; set; }

        [ForeignKey(nameof(CashierId))]
        public virtual Employee? Cashier { get; set; }

        // Commission for cashier
        [Column(TypeName = "decimal(18,2)")]
        public decimal CashierCommission { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal AppliedCommissionRate { get; set; }

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Tax { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingCost { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [MaxLength(50)]
        public string? PaymentMethod { get; set; }

        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        [MaxLength(50)]
        public string? ShippingMethod { get; set; }

        public DateTime? ShippedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public bool IsDeleted { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Relations
        public virtual ICollection<OrderLine> OrderLines { get; set; }
            = new List<OrderLine>();

        public virtual ICollection<CommissionTransaction> CommissionTransactions { get; set; }
            = new List<CommissionTransaction>();
    }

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