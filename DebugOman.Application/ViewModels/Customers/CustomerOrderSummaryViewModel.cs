namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerOrderSummaryViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int ItemsCount { get; set; }
        public string? ShippingMethod { get; set; }
        public DateTime? ShippedDate { get; set; }

        // Computed property
        public string FormattedOrderDate => OrderDate.ToString("yyyy-MM-dd HH:mm");
        public string FormattedTotalAmount => TotalAmount.ToString("C");
        public string StatusBadgeClass => GetStatusBadgeClass(Status);

        private string GetStatusBadgeClass(string status)
        {
            return status switch
            {
                "Pending" => "badge bg-warning text-dark",
                "Processing" => "badge bg-info",
                "Shipped" => "badge bg-primary",
                "Delivered" => "badge bg-success",
                "Cancelled" => "badge bg-danger",
                _ => "badge bg-secondary"
            };
        }
    }
}