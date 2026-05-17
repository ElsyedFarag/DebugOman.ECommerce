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
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate,
            string? actionType,
            string? entity,
            string? userId,
            int page = 1,
            int pageSize = 20)
        {
            var pagedResult = await _auditLogService.GetPagedAsync(
                fromDate, toDate, actionType, entity, userId, page, pageSize);

            ViewBag.Actions = await _auditLogService.GetDistinctActionsAsync();
            ViewBag.Entities = await _auditLogService.GetDistinctEntitiesAsync();

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedAction = actionType;
            ViewBag.SelectedEntity = entity;
            ViewBag.SelectedUserId = userId;

            ViewBag.TotalCount = pagedResult.TotalCount;
            ViewBag.SuccessCount = pagedResult.SuccessCount;
            ViewBag.FailedCount = pagedResult.FailedCount;

            ViewBag.PageIndex = pagedResult.PageIndex;
            ViewBag.PageSize = pagedResult.PageSize;
            ViewBag.TotalPages = pagedResult.TotalPages;
            ViewBag.HasPreviousPage = pagedResult.HasPreviousPage;
            ViewBag.HasNextPage = pagedResult.HasNextPage;

            return View(pagedResult.Items);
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