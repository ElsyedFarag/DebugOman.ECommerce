using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Notifications
{
    public class SendNotificationViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public NotificationType Type { get; set; } = NotificationType.Info;
        public string? Link { get; set; }
    }

    public class SendBulkNotificationViewModel
    {
        public List<string> UserIds { get; set; } = new();
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public NotificationType Type { get; set; } = NotificationType.Info;
        public string? Link { get; set; }
    }
}
