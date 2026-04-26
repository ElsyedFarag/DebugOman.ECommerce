namespace DebugOman.Domain.Enums
{
    public enum DeliveryNoteStatus
    {
        Pending = 0,
        InTransit = 1,
        PartiallyDelivered = 2,
        Delivered = 3,
        Returned = 4,
        Cancelled = 5
    }
}