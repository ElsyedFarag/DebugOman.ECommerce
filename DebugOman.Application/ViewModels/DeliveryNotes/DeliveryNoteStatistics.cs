namespace DebugOman.Application.ViewModels.DeliveryNotes
{
    public class DeliveryNoteStatistics
    {
        public int TotalDeliveryNotes { get; set; }
        public int PendingCount { get; set; }
        public int InTransitCount { get; set; }
        public int PartiallyDeliveredCount { get; set; }
        public int DeliveredCount { get; set; }
        public int ReturnedCount { get; set; }
        public int CancelledCount { get; set; }
        public int OnTimeDeliveries { get; set; }
        public int LateDeliveries { get; set; }
        public double OnTimeDeliveryRate { get; set; }
        public double AverageDeliveryTimeHours { get; set; }
    }
}