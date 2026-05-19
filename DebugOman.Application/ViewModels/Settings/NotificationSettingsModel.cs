namespace DebugOman.Application.ViewModels.Settings
{
    public class NotificationSettingsModel
    {
        public bool SendOrderConfirmationEmail { get; set; }
        public bool SendOrderStatusUpdateEmail { get; set; }
        public bool SendAdminNewOrderNotification { get; set; }
        public string AdminNotificationEmails { get; set; }
        public bool SendLowStockNotification { get; set; }
    }
}
