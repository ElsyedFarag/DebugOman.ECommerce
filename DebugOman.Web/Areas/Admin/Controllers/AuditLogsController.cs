using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AuditLogsController : Controller
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogsController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? actionType, string? entity, string? userId)
        {
            // Get all logs first
            var allLogs = await _auditLogService.GetAllAsync(null, null);

            // Log for debugging
            var totalLogsCount = allLogs.Count();
            System.Diagnostics.Debug.WriteLine($"Total logs in database: {totalLogsCount}");

            // Apply date filters
            var logs = allLogs.AsEnumerable();

            if (fromDate.HasValue)
            {
                logs = logs.Where(x => x.CreatedAt.Date >= fromDate.Value.Date);
            }
            if (toDate.HasValue)
            {
                logs = logs.Where(x => x.CreatedAt.Date <= toDate.Value.Date);
            }

            // Apply other filters - Changed parameter name from 'action' to 'actionType'
            if (!string.IsNullOrEmpty(actionType))
                logs = logs.Where(x => x.Action == actionType);
            if (!string.IsNullOrEmpty(entity))
                logs = logs.Where(x => x.Entity == entity);
            if (!string.IsNullOrEmpty(userId))
                logs = logs.Where(x => x.UserId == userId);

            // Get statistics for filters
            var actionStats = await _auditLogService.GetActionStatisticsAsync(fromDate, toDate);
            var entityStats = await _auditLogService.GetEntityStatisticsAsync(fromDate, toDate);

            ViewBag.Actions = actionStats.Keys;
            ViewBag.Entities = entityStats.Keys;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedAction = actionType; // Changed
            ViewBag.SelectedEntity = entity;
            ViewBag.TotalCount = logs.Count();
            ViewBag.SuccessCount = logs.Count(x => x.IsSuccess);
            ViewBag.FailedCount = logs.Count(x => !x.IsSuccess);

            // Add debug info to view
            ViewBag.DebugInfo = $"Total in DB: {totalLogsCount}, Filtered: {logs.Count()}";

            return View(logs.OrderByDescending(x => x.CreatedAt));
        }

        public async Task<IActionResult> Details(long id)
        {
            var log = await _auditLogService.GetByIdAsync(id);
            if (log == null)
                return NotFound();

            return View(log);
        }

        public async Task<IActionResult> Statistics(int days = 30)
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);
            var actionStats = await _auditLogService.GetActionStatisticsAsync(fromDate, null);
            var entityStats = await _auditLogService.GetEntityStatisticsAsync(fromDate, null);
            var userStats = await _auditLogService.GetUserActivityStatisticsAsync(days);
            var totalCount = await _auditLogService.GetCountAsync(fromDate, null);

            ViewBag.ActionStats = actionStats;
            ViewBag.EntityStats = entityStats;
            ViewBag.UserStats = userStats;
            ViewBag.TotalCount = totalCount;
            ViewBag.Days = days;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Export(DateTime? fromDate, DateTime? toDate)
        {
            var report = await _auditLogService.ExportToCsvAsync(fromDate, toDate);
            return File(report, "text/csv", $"AuditLogs_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }

        [HttpPost]
        public async Task<IActionResult> Cleanup(int daysToKeep = 90)
        {
            await _auditLogService.CleanupOldLogsAsync(daysToKeep);
            TempData["Success"] = $"Old audit logs (older than {daysToKeep} days) have been deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetByEntity(string entity, string? entityId)
        {
            var logs = await _auditLogService.GetByEntityAsync(entity, entityId);
            return Json(logs);
        }

        [HttpGet]
        public async Task<IActionResult> GetByUser(string userId)
        {
            var logs = await _auditLogService.GetByUserAsync(userId);
            return Json(logs);
        }
    }
}