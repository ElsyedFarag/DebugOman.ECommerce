using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerOrderDetailsViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }

        // Customer Info
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }

        // Financial
        public decimal SubTotal { get; set; }
        public decimal Tax { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? GrandTotal { get; set; }

        // Shipping & Payment
        public string? ShippingMethod { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentStatus { get; set; }

        // Dates
        public DateTime? ShippedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public string? Notes { get; set; }

        // Order Items
        public List<CustomerOrderLineViewModel> OrderLines { get; set; } = new();

        // Computed properties
        public string FormattedOrderDate => OrderDate.ToString("yyyy-MM-dd HH:mm");
        public string FormattedTotalAmount => TotalAmount.ToString("C");
        public string StatusBadgeClass => GetStatusBadgeClass(Status);

        private string GetStatusBadgeClass(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Draft => "badge bg-secondary",

                OrderStatus.Pending => "badge bg-warning text-dark",

                OrderStatus.Confirmed => "badge bg-primary",

                OrderStatus.Processing => "badge bg-info",

                OrderStatus.ReadyToShip => "badge bg-info text-dark",

                OrderStatus.Shipped => "badge bg-primary",

                OrderStatus.Delivered => "badge bg-success",

                OrderStatus.Completed => "badge bg-success",

                OrderStatus.Cancelled => "badge bg-danger",

                _ => "badge bg-dark"
            };
        }
    }
}