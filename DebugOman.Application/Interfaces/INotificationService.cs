using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface INotificationService
    {
        Task SendNotificationAsync(
            string userId,
            string title,
            string message,
            NotificationType type,
            string? link = null);

        Task SendBulkNotificationAsync(
            List<string> userIds,
            string title,
            string message,
            NotificationType type,
            string? link = null);

        Task<List<Notification>> GetUserNotificationsAsync(
            string userId,
            int count = 10);

        Task<int> GetUnreadCountAsync(string userId);

        Task MarkAsReadAsync(int notificationId);

        Task MarkAllAsReadAsync(string userId);
    }
}