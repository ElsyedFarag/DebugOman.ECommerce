namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class DeliveryNoteItemViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductSku { get; set; }
        public string? ProductDescription { get; set; }
        public int QuantityDelivered { get; set; }
        public int QuantityRemaining { get; set; }
        public string? Notes { get; set; }
        public int? QuotationItemId { get; set; }
    }
}
