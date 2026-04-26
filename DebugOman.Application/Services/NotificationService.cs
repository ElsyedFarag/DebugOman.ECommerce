using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using DebugOman.Application.Hubs;

namespace DebugOman.Application.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationService(
            IHubContext<NotificationHub> hubContext,
            IUnitOfWork unitOfWork)
        {
            _hubContext = hubContext;
            _unitOfWork = unitOfWork;
        }

        public async Task SendNotificationAsync(
            string userId,
            string title,
            string message,
            NotificationType type,
            string? link = null)
        {
            var notification = new Notification
            {
                Title = title,
                Message = message,
                Type = type,
                Icon = GetIconByType(type),
                Link = link,
                UserId = userId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Notification>().AddAsync(notification);
            await _unitOfWork.SaveChangesAsync();

            await _hubContext.Clients.User(userId)
                 .SendAsync("ReceiveNotification", new
                 {
                     id = notification.Id,
                     title,
                     message,
                     type = type.ToString().ToLower(),
                     icon = notification.Icon,
                     createdAt = notification.CreatedAt.ToUniversalTime().ToString("o"),
                     link = link
                 });
        }

        public async Task SendBulkNotificationAsync(
            List<string> userIds,
            string title,
            string message,
            NotificationType type,
            string? link = null)
        {
            var notifications = new List<Notification>();

            foreach (var userId in userIds)
            {
                notifications.Add(new Notification
                {
                    Title = title,
                    Message = message,
                    Type = type,
                    Icon = GetIconByType(type),
                    Link = link,
                    UserId = userId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _unitOfWork.Repository<Notification>().AddRangeAsync(notifications);
            await _unitOfWork.SaveChangesAsync();

            // إرسال إشعارات فورية لجميع المستخدمين
            foreach (var userId in userIds)
            {
                await _hubContext.Clients.User(userId)
                    .SendAsync("ReceiveNotification", new
                    {
                        title,
                        message,
                        type = type.ToString().ToLower(),
                        icon = GetIconByType(type),
                        createdAt = DateTime.UtcNow,
                        link = link
                    });
            }
        }

        public async Task<List<Notification>> GetUserNotificationsAsync(
            string userId,
            int count = 10)
        {
            return await _unitOfWork.Repository<Notification>()
                .Query()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            return await _unitOfWork.Repository<Notification>()
                .Query()
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        public async Task MarkAsReadAsync(int notificationId)
        {
            var notification = await _unitOfWork.Repository<Notification>()
                .GetByIdAsync(notificationId);

            if (notification != null && !notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;

                _unitOfWork.Repository<Notification>().Update(notification);
                await _unitOfWork.SaveChangesAsync();

                // إعلام المستخدم بتحديث حالة الإشعار
                await _hubContext.Clients.User(notification.UserId)
                    .SendAsync("NotificationMarkedAsRead", notificationId);
            }
        }

        public async Task MarkAllAsReadAsync(string userId)
        {
            var notifications = await _unitOfWork.Repository<Notification>()
                .Query()
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
            }

             _unitOfWork.Repository<Notification>().UpdateRange(notifications);
            await _unitOfWork.SaveChangesAsync();

            // إعلام المستخدم بتمييز الكل كمقروء
            await _hubContext.Clients.User(userId)
                .SendAsync("AllNotificationsMarkedAsRead");
        }

        private static string GetIconByType(NotificationType type)
        {
            return type switch
            {
                NotificationType.Success => "bi-check-circle-fill",
                NotificationType.Warning => "bi-exclamation-triangle-fill",
                NotificationType.Danger => "bi-x-circle-fill",
                NotificationType.Info => "bi-info-circle-fill",
                _ => "bi-bell-fill"
            };
        }
    }
}