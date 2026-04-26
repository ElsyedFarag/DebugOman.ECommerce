using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.APIs
{

    [Route("api/admin/[controller]")]
    [ApiController]
    public class ActivityFeedController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;

        public ActivityFeedController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        [HttpGet("recent")]
        public async Task<IActionResult> GetRecentActivities(int count = 20)
        {
            var activities = await _auditLogService.GetRecentLogsAsync(count);
            return Ok(activities.Select(a => new
            {
                a.Id,
                a.UserName,
                a.Action,
                a.Entity,
                a.EntityId,
                a.Description,
                a.IpAddress,
                a.IsSuccess,
                CreatedAt = a.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                TimeAgo = GetTimeAgo(a.CreatedAt),
                ActionIcon = GetActionIcon(a.Action),
                ActionColor = GetActionColor(a.Action)
            }));
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _auditLogService.GetActivityFeedStatsAsync();
            return Ok(stats);
        }

        [HttpGet("newer")]
        public async Task<IActionResult> GetNewerActivities(int lastLogId, int count = 20)
        {
            var activities = await _auditLogService.GetNewerLogsAsync(lastLogId, count);
            return Ok(activities.Select(a => new
            {
                a.Id,
                a.UserName,
                a.Action,
                a.Entity,
                a.EntityId,
                a.Description,
                a.IpAddress,
                a.IsSuccess,
                CreatedAt = a.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                TimeAgo = GetTimeAgo(a.CreatedAt),
                ActionIcon = GetActionIcon(a.Action),
                ActionColor = GetActionColor(a.Action)
            }));
        }

        private string GetTimeAgo(DateTime dateTime)
        {
            var timeSpan = DateTime.UtcNow - dateTime;
            if (timeSpan.TotalSeconds < 60)
                return $"{timeSpan.Seconds} seconds ago";
            if (timeSpan.TotalMinutes < 60)
                return $"{timeSpan.Minutes} minute{(timeSpan.Minutes > 1 ? "s" : "")} ago";
            if (timeSpan.TotalHours < 24)
                return $"{timeSpan.Hours} hour{(timeSpan.Hours > 1 ? "s" : "")} ago";
            return $"{timeSpan.Days} day{(timeSpan.Days > 1 ? "s" : "")} ago";
        }

        private string GetActionIcon(string action)
        {
            return action switch
            {
                "Create" => "bi-plus-circle",
                "Update" => "bi-pencil-square",
                "Delete" => "bi-trash",
                "Login" => "bi-box-arrow-in-right",
                "Logout" => "bi-box-arrow-right",
                "Approve" => "bi-check2-circle",
                "Pay" => "bi-cash",
                "Export" => "bi-download",
                "Import" => "bi-upload",
                "View" => "bi-eye",
                "Generate" => "bi-file-text",
                _ => "bi-activity"
            };
        }

        private string GetActionColor(string action)
        {
            return action switch
            {
                "Create" => "#198754",
                "Update" => "#0d6efd",
                "Delete" => "#dc3545",
                "Login" => "#0dcaf0",
                "Approve" => "#198754",
                "Pay" => "#ffc107",
                "Export" => "#6f42c1",
                _ => "#6c757d"
            };
        }
    }

}
