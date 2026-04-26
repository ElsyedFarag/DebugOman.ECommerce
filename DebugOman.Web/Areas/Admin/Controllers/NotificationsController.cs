using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using DebugOman.Domain.Entities;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // ✅ GET: Admin/Notifications/GetUnreadCount
        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId))
                    return Json(new { count = 0 });

                var count = await _notificationService.GetUnreadCountAsync(userId);
                return Json(new { count = count });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetUnreadCount: {ex.Message}");
                return Json(new { count = 0 });
            }
        }

        // ✅ GET: Admin/Notifications/GetLatest
        [HttpGet]
        public async Task<IActionResult> GetLatest(int count = 10)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId))
                    return Json(new List<Notification>());

                var notifications = await _notificationService.GetUserNotificationsAsync(userId, count);
                return Json(notifications);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetLatest: {ex.Message}");
                return Json(new List<Notification>());
            }
        }

        // ✅ POST: Admin/Notifications/MarkAsRead/{id}
        [HttpPost("{id}")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            try
            {
                await _notificationService.MarkAsReadAsync(id);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in MarkAsRead: {ex.Message}");
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        // ✅ POST: Admin/Notifications/MarkAllAsRead
        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (string.IsNullOrEmpty(userId))
                    return BadRequest(new { success = false });

                await _notificationService.MarkAllAsReadAsync(userId);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in MarkAllAsRead: {ex.Message}");
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        // ✅ عرض صفحة الإشعارات
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var notifications = await _notificationService.GetUserNotificationsAsync(userId, 50);
            return View(notifications);
        }
    }
}