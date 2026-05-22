using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Orders
{
    public class OrderDetailsViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public OrderSource Source { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Financial
        public decimal SubTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal CouponDiscountAmount { get; set; }
        public string? CouponCode { get; set; }

        // Shipping
        public string? ShippingMethod { get; set; }
        public DateTime? ShippedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public string? Notes { get; set; }

        // Commission
        public decimal AppliedCommissionRate { get; set; }
        public decimal CashierCommission { get; set; }

        // Navigation Properties
        public CustomerViewModel? Customer { get; set; }
        public CashierViewModel? Cashier { get; set; }

        // Order Items
        public List<OrderLineViewModel> OrderLines { get; set; } = new();

        // Allowed Status Transitions
        public List<OrderStatus> AllowedStatusTransitions { get; set; } = new();
    }
}