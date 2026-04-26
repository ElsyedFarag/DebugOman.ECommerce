namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class CreditNoteItemViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => UnitPrice * Quantity;
        public string? ReturnReason { get; set; }
        public int? QuotationItemId { get; set; }
        public int? DeliveryNoteItemId { get; set; }
    }
}