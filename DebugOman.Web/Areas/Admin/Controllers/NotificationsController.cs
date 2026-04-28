using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using DebugOman.Domain.Entities;
using DebugOman.Application.ViewModels.Notifications;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [Route("Admin/[controller]")]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<NotificationsController> _logger;

        public NotificationsController(
            INotificationService notificationService,
            IAuditLogService auditLogService,
            ILogger<NotificationsController> logger)
        {
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _auditLogService = auditLogService ?? throw new ArgumentNullException(nameof(auditLogService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

        #region GET: API Endpoints

        [HttpGet("GetUnreadCount")]
        public async Task<IActionResult> GetUnreadCount()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId) || userId == "Unknown")
                    return Json(new { count = 0 });

                var count = await _notificationService.GetUnreadCountAsync(userId);
                return Json(new { count = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetUnreadCount for user {UserId}", GetCurrentUserId());
                return Json(new { count = 0 });
            }
        }

        [HttpGet("GetLatest")]
        public async Task<IActionResult> GetLatest(int count = 10)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId) || userId == "Unknown")
                    return Json(new List<Notification>());

                var notifications = await _notificationService.GetUserNotificationsAsync(userId, count);

                var result = notifications.Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    Type = n.Type.ToString().ToLower(),
                    n.Icon,
                    n.Link,
                    n.IsRead,
                    CreatedAt = n.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                    ReadAt = n.ReadAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                });

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetLatest for user {UserId}", GetCurrentUserId());
                return Json(new List<Notification>());
            }
        }

        [HttpGet("GetDetails/{id}")]
        public async Task<IActionResult> GetDetails(int id)
        {
            try
            {
                var notification = await _notificationService.GetNotificationByIdAsync(id);
                if (notification == null)
                {
                    return NotFound(new { success = false, error = "Notification not found" });
                }

                var userId = GetCurrentUserId();
                if (notification.UserId != userId && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                var result = new
                {
                    notification.Id,
                    notification.Title,
                    notification.Message,
                    Type = notification.Type.ToString().ToLower(),
                    notification.Icon,
                    notification.Link,
                    notification.UserId,
                    notification.IsRead,
                    CreatedAt = notification.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                    ReadAt = notification.ReadAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                };

                return Ok(new { success = true, notification = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting notification details for {NotificationId}", id);
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region POST: Update Operations

        [HttpPost("MarkAsRead")]
        public async Task<IActionResult> MarkAsRead([FromBody] int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new { success = false, error = "Invalid notification ID" });

                var notification = await _notificationService.GetNotificationByIdAsync(id);
                if (notification == null)
                    return NotFound(new { success = false, error = "Notification not found" });

                var userId = GetCurrentUserId();
                if (notification.UserId != userId && !User.IsInRole("Admin"))
                    return Forbid();

                await _notificationService.MarkAsReadAsync(id);

                // تسجيل عملية تحديث حالة الإشعار
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "MarkAsRead", "Notification", id.ToString(),
                    $"Notification '{notification.Title}' marked as read",
                    null, null,
                    "Notifications", "MarkAsRead", true, null
                );

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MarkAsRead for notification {NotificationId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Notification", id.ToString(),
                    $"Failed to mark notification as read: {ex.Message}", null, null,
                    "Notifications", "MarkAsRead", false, ex.Message
                );
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        [HttpPost("MarkAllAsRead")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId) || userId == "Unknown")
                    return BadRequest(new { success = false, error = "User not authenticated" });

                var unreadCount = await _notificationService.GetUnreadCountAsync(userId);

                if (unreadCount == 0)
                {
                    return Ok(new { success = true, markedCount = 0, message = "No unread notifications" });
                }

                await _notificationService.MarkAllAsReadAsync(userId);

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "MarkAllAsRead", "Notification", null,
                    $"Marked all notifications as read. Total unread: {unreadCount}",
                    null, null,
                    "Notifications", "MarkAllAsRead", true, null
                );

                return Ok(new { success = true, markedCount = unreadCount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MarkAllAsRead for user {UserId}", GetCurrentUserId());
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region POST: Delete Operations

        [HttpPost("Delete")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new { success = false, error = "Invalid notification ID" });

                var notification = await _notificationService.GetNotificationByIdAsync(id);
                if (notification == null)
                    return NotFound(new { success = false, error = "Notification not found" });

                var userId = GetCurrentUserId();
                if (notification.UserId != userId && !User.IsInRole("Admin"))
                    return Forbid();

                await _notificationService.DeleteNotificationAsync(id);

                await _auditLogService.LogDeleteAsync(
                    notification,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Notification",
                    id.ToString()
                );

                _logger.LogInformation("Notification deleted by {User}: {NotificationId} - {Title}",
                    GetCurrentUserName(), id, notification.Title);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting notification {NotificationId}", id);
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        [HttpPost("DeleteAll")]
        public async Task<IActionResult> DeleteAll()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId) || userId == "Unknown")
                    return BadRequest(new { success = false, error = "User not authenticated" });

                var notifications = await _notificationService.GetUserNotificationsAsync(userId, 1000);
                var count = notifications.Count();

                if (count == 0)
                {
                    return Ok(new { success = true, deletedCount = 0, message = "No notifications to delete" });
                }

                await _notificationService.DeleteAllNotificationsAsync(userId);

                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "DeleteAll", "Notification", null,
                    $"Deleted all notifications. Total deleted: {count}",
                    null, null,
                    "Notifications", "DeleteAll", true, null
                );

                _logger.LogInformation("All notifications deleted by {User}. Deleted count: {Count}",
                    GetCurrentUserName(), count);

                return Ok(new { success = true, deletedCount = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting all notifications for user {UserId}", GetCurrentUserId());
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region POST: Send Operations (Admin Only)

        [HttpPost("Send")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Send([FromBody] SendNotificationViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)) });
                }

                if (string.IsNullOrEmpty(model.UserId) || string.IsNullOrEmpty(model.Title) || string.IsNullOrEmpty(model.Message))
                {
                    return BadRequest(new { success = false, error = "UserId, Title and Message are required" });
                }

                await _notificationService.SendNotificationAsync(
                    model.UserId,
                    model.Title,
                    model.Message,
                    model.Type,
                    model.Link
                );

                _logger.LogInformation("Notification sent by {User} to {TargetUser}: {Title}",
                    GetCurrentUserName(), model.UserId, model.Title);

                return Ok(new { success = true, message = "Notification sent successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to user {TargetUserId}", model?.UserId);
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        [HttpPost("SendBulk")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SendBulk([FromBody] SendBulkNotificationViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)) });
                }

                if (model.UserIds == null || !model.UserIds.Any() || string.IsNullOrEmpty(model.Title) || string.IsNullOrEmpty(model.Message))
                {
                    return BadRequest(new { success = false, error = "UserIds, Title and Message are required" });
                }

                await _notificationService.SendBulkNotificationAsync(
                    model.UserIds,
                    model.Title,
                    model.Message,
                    model.Type,
                    model.Link
                );

                _logger.LogInformation("Bulk notification sent by {User} to {Count} users: {Title}",
                    GetCurrentUserName(), model.UserIds.Count, model.Title);

                return Ok(new { success = true, message = $"Notification sent to {model.UserIds.Count} users successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending bulk notification to {Count} users", model?.UserIds?.Count);
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        #endregion

        #region Views

        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId) || userId == "Unknown")
                    return Challenge();

                var notifications = await _notificationService.GetUserNotificationsAsync(userId, 50);
                var unreadCount = await _notificationService.GetUnreadCountAsync(userId);

                ViewBag.UnreadCount = unreadCount;
                ViewBag.TotalCount = notifications.Count();

                return View(notifications);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading notifications index for user {UserId}", GetCurrentUserId());
                TempData["Error"] = "An error occurred while loading notifications.";
                return View(new List<Notification>());
            }
        }

        #endregion
    }
}