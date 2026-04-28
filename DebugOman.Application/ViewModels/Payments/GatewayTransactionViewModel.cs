namespace DebugOman.Application.ViewModels.Payments
{
    public class GatewayTransactionViewModel
    {
        public int Id { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string? GatewayTransactionId { get; set; }
        public decimal Amount { get; set; }
        public string? Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ErrorMessage { get; set; }
        public string StatusBadgeClass => Status?.ToLower() switch
        {
            "completed" => "success",
            "failed" => "danger",
            "pending" => "warning",
            _ => "secondary"
        };
    }
}