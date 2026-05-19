namespace DebugOman.Application.ViewModels.Settings
{
    public class OrderSettingsModel
    {
        public bool AllowGuestCheckout { get; set; }
        public bool RequireLoginForCheckout { get; set; }
        public bool EnableOrderTracking { get; set; }
        public int AutoCancelOrderDays { get; set; }
        public int AutoCompleteOrderDays { get; set; }
    }
}
