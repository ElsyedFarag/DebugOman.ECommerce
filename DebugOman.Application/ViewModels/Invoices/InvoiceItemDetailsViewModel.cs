namespace DebugOman.Application.ViewModels.Invoices
{
    public class InvoiceItemDetailsViewModel
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductNameSnapshot { get; set; } = string.Empty;
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
    }
}