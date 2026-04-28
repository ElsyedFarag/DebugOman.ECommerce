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
            try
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


                // إرسال إشعار فوري عبر SignalR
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
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task SendBulkNotificationAsync(
            List<string> userIds,
            string title,
            string message,
            NotificationType type,
            string? link = null)
        {
            try
            {
                var notifications = new List<Notification>();
                var notificationIds = new List<int>();

                foreach (var userId in userIds)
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
                    notifications.Add(notification);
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
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<List<Notification>> GetUserNotificationsAsync(
            string userId,
            int count = 10)
        {
            try
            {
                var notifications = await _unitOfWork.Repository<Notification>()
                    .Query()
                    .Where(n => n.UserId == userId)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(count)
                    .ToListAsync();

                // لا نسجل عمليات القراءة المتكررة في Audit Log لتجنب التضخم
                return notifications;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            try
            {
                var count = await _unitOfWork.Repository<Notification>()
                    .Query()
                    .CountAsync(n => n.UserId == userId && !n.IsRead);

                return count;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task MarkAsReadAsync(int notificationId)
        {
            try
            {
                var notification = await _unitOfWork.Repository<Notification>()
                    .GetByIdAsync(notificationId);

                if (notification != null && !notification.IsRead)
                {
                    var oldState = new { IsRead = notification.IsRead, ReadAt = notification.ReadAt };

                    notification.IsRead = true;
                    notification.ReadAt = DateTime.UtcNow;

                    _unitOfWork.Repository<Notification>().Update(notification);
                    await _unitOfWork.SaveChangesAsync();

                    // إعلام المستخدم بتحديث حالة الإشعار
                    await _hubContext.Clients.User(notification.UserId)
                        .SendAsync("NotificationMarkedAsRead", notificationId);
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task MarkAllAsReadAsync(string userId)
        {
            try
            {
                var notifications = await _unitOfWork.Repository<Notification>()
                    .Query()
                    .Where(n => n.UserId == userId && !n.IsRead)
                    .ToListAsync();

                var count = notifications.Count;
                var oldStates = notifications.Select(n => new { n.Id, n.IsRead, n.ReadAt }).ToList();

                foreach (var notification in notifications)
                {
                    notification.IsRead = true;
                    notification.ReadAt = DateTime.UtcNow;
                }

                _unitOfWork.Repository<Notification>().UpdateRange(notifications);
                await _unitOfWork.SaveChangesAsync();

                // تسجيل عملية تحديث جميع الإشعارات في Audit Log
                // إعلام المستخدم بتمييز الكل كمقروء
                await _hubContext.Clients.User(userId)
                    .SendAsync("AllNotificationsMarkedAsRead");
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<Notification?> GetNotificationByIdAsync(int id)
        {
            try
            {
                return await _unitOfWork.Repository<Notification>()
                    .GetByIdAsync(id);
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task DeleteNotificationAsync(int id)
        {
            try
            {
                var notification = await _unitOfWork.Repository<Notification>()
                    .GetByIdAsync(id);

                if (notification != null)
                {
                    // إعلام المستخدم بحذف الإشعار
                    await _hubContext.Clients.User(notification.UserId)
                        .SendAsync("NotificationDeleted", id);
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task DeleteAllNotificationsAsync(string userId)
        {
            try
            {
                var notifications = await _unitOfWork.Repository<Notification>()
                    .Query()
                    .Where(n => n.UserId == userId)
                    .ToListAsync();

                var count = notifications.Count;

                if (count > 0)
                {

                    _unitOfWork.Repository<Notification>().DeleteRange(notifications);
                    await _unitOfWork.SaveChangesAsync();

                    // إعلام المستخدم بحذف جميع الإشعارات
                    await _hubContext.Clients.User(userId)
                        .SendAsync("AllNotificationsDeleted");
                }
            }
            catch (Exception ex)
            {
                throw;
            }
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