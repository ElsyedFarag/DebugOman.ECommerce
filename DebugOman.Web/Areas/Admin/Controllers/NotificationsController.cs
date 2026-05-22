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
    public class NotificationsController(
        INotificationService notificationService,
        ILogger<NotificationsController> logger) : Controller
    {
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

                var count = await notificationService.GetUnreadCountAsync(userId);
                return Json(new { count = count });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in GetUnreadCount for user {UserId}", GetCurrentUserId());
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

                var notifications = await notificationService.GetUserNotificationsAsync(userId, count);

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
                logger.LogError(ex, "Error in GetLatest for user {UserId}", GetCurrentUserId());
                return Json(new List<Notification>());
            }
        }

        [HttpGet("GetDetails/{id}")]
        public async Task<IActionResult> GetDetails(int id)
        {
            try
            {
                var notification = await notificationService.GetNotificationByIdAsync(id);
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
                logger.LogError(ex, "Error getting notification details for {NotificationId}", id);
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

                var notification = await notificationService.GetNotificationByIdAsync(id);
                if (notification == null)
                    return NotFound(new { success = false, error = "Notification not found" });

                var userId = GetCurrentUserId();
                if (notification.UserId != userId && !User.IsInRole("Admin"))
                    return Forbid();

                await notificationService.MarkAsReadAsync(id);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in MarkAsRead for notification {NotificationId}", id);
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

                var unreadCount = await notificationService.GetUnreadCountAsync(userId);

                if (unreadCount == 0)
                {
                    return Ok(new { success = true, markedCount = 0, message = "No unread notifications" });
                }

                await notificationService.MarkAllAsReadAsync(userId);
                return Ok(new { success = true, markedCount = unreadCount });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in MarkAllAsRead for user {UserId}", GetCurrentUserId());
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

                var notification = await notificationService.GetNotificationByIdAsync(id);
                if (notification == null)
                    return NotFound(new { success = false, error = "Notification not found" });

                var userId = GetCurrentUserId();
                if (notification.UserId != userId && !User.IsInRole("Admin"))
                    return Forbid();

                await notificationService.DeleteNotificationAsync(id);
                logger.LogInformation("Notification deleted by {User}: {NotificationId} - {Title}",
                    GetCurrentUserName(), id, notification.Title);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting notification {NotificationId}", id);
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

                var notifications = await notificationService.GetUserNotificationsAsync(userId, 1000);
                var count = notifications.Count();

                if (count == 0)
                {
                    return Ok(new { success = true, deletedCount = 0, message = "No notifications to delete" });
                }

                await notificationService.DeleteAllNotificationsAsync(userId);
                logger.LogInformation("All notifications deleted by {User}. Deleted count: {Count}",
                    GetCurrentUserName(), count);

                return Ok(new { success = true, deletedCount = count });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting all notifications for user {UserId}", GetCurrentUserId());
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

                await notificationService.SendNotificationAsync(
                    model.UserId,
                    model.Title,
                    model.Message,
                    model.Type,
                    model.Link
                );

                logger.LogInformation("Notification sent by {User} to {TargetUser}: {Title}",
                    GetCurrentUserName(), model.UserId, model.Title);

                return Ok(new { success = true, message = "Notification sent successfully" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending notification to user {TargetUserId}", model?.UserId);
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

                await notificationService.SendBulkNotificationAsync(
                    model.UserIds,
                    model.Title,
                    model.Message,
                    model.Type,
                    model.Link
                );

                logger.LogInformation("Bulk notification sent by {User} to {Count} users: {Title}",
                    GetCurrentUserName(), model.UserIds.Count, model.Title);

                return Ok(new { success = true, message = $"Notification sent to {model.UserIds.Count} users successfully" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending bulk notification to {Count} users", model?.UserIds?.Count);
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

                var notifications = await notificationService.GetUserNotificationsAsync(userId, 50);
                var unreadCount = await notificationService.GetUnreadCountAsync(userId);

                ViewBag.UnreadCount = unreadCount;
                ViewBag.TotalCount = notifications.Count();

                return View(notifications);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading notifications index for user {UserId}", GetCurrentUserId());
                TempData["Error"] = "An error occurred while loading notifications.";
                return View(new List<Notification>());
            }
        }

        #endregion
    }
}