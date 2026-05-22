namespace DebugOman.Domain.Entities
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string OrderNumber { get; set; } = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}";

        // POS / Online
        [Required]
        public OrderSource Source { get; set; }

        // Customer (nullable for POS orders)
        public int? CustomerId { get; set; }
        public virtual Customer? Customer { get; set; }
        public string? CustomerName { get; set; }       
        public string? CustomerEmail { get; set; }         
        public string? CustomerPhone { get; set; }


        public string? ShippingAddress { get; set; }    
        public string? ShippingCity { get; set; }      
        public string? ShippingState { get; set; }    
        public string? ShippingZipCode { get; set; }

        // Cashier / Employee
        public int? CashierId { get; set; }

        [ForeignKey(nameof(CashierId))]
        public virtual Employee? Cashier { get; set; }

        // Commission for cashier
        [Column(TypeName = "decimal(18,2)")]
        public decimal CashierCommission { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal AppliedCommissionRate { get; set; }

        public string? CouponCode { get; set; }

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; }
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal CouponDiscountAmount { get; set; }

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
        public DateTime? DeletedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Relations
        public virtual ICollection<OrderLine> OrderLines { get; set; }
            = new List<OrderLine>();
        public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

        public virtual ICollection<CommissionTransaction> CommissionTransactions { get; set; }
            = new List<CommissionTransaction>();
    }
}