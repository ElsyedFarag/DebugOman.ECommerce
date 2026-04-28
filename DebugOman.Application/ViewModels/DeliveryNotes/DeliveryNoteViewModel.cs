using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class DeliveryNoteViewModel
    {
        public int Id { get; set; }
        public string DeliveryNoteNumber { get; set; } = string.Empty;
        public int? QuotationId { get; set; }
        public string? QuotationNumber { get; set; }
        public int CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerAddress { get; set; }
        public int? PreparedById { get; set; }
        public string? PreparedByName { get; set; }
        public DateTime DeliveryDate { get; set; }
        public DateTime? ExpectedDeliveryDate { get; set; }
        public string? ShippingAddress { get; set; }
        public string? TrackingNumber { get; set; }
        public string? Carrier { get; set; }
        public DeliveryNoteStatus Status { get; set; }
        public string StatusName => Status.ToString();
        public string? Notes { get; set; }
        public bool IsFullyDelivered { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public string? ReceivedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<DeliveryNoteItemViewModel> Items { get; set; } = new();
    }
}
