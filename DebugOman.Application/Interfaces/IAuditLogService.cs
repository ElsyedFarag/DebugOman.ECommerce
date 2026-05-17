using DebugOman.Application.ViewModels.AuditLogs;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IAuditLogService
    {

        Task<AuditLogPagedResult> GetPagedAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? actionType = null,
            string? entity = null,
            string? userId = null,
            int pageIndex = 1,
            int pageSize = 20);

        Task<IEnumerable<string>> GetDistinctActionsAsync();
        Task<IEnumerable<string>> GetDistinctEntitiesAsync();
        Task<int> GetFilteredCountAsync(DateTime? fromDate, DateTime? toDate, string? actionType, string? entity, string? userId);
        Task LogAsync(
            string userId,
            string userName,
            string action,
            string entity,
            string? entityId = null,
            string? description = null,
            string? oldValues = null,
            string? newValues = null,
            string? controller = null,
            string? actionMethod = null,
            bool isSuccess = true,
            string? errorMessage = null
        );

        Task LogCreateAsync<T>(T entity, string userId, string userName, string entityName, string? entityId = null);
        Task LogUpdateAsync<T>(T oldEntity, T newEntity, string userId, string userName, string entityName, string entityId);
        Task LogDeleteAsync<T>(T entity, string userId, string userName, string entityName, string entityId);
        Task LogViewAsync(string userId, string userName, string entity, string? entityId = null);
        Task LogExportAsync(string userId, string userName, string entity, string format = "CSV");
        Task LogApproveAsync(string userId, string userName, string entity, string entityId, string? description = null);
        Task LogPayAsync(string userId, string userName, string entity, string entityId, decimal amount);

        Task<IEnumerable<AuditLog>> GetAllAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<AuditLog>> GetByUserAsync(string userId);
        Task<IEnumerable<AuditLog>> GetByEntityAsync(string entity, string? entityId = null);
        Task<IEnumerable<AuditLog>> GetByActionAsync(string action);
        Task<AuditLog?> GetByIdAsync(long id);

        Task<int> GetCountAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetActionStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetEntityStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, int>> GetUserActivityStatisticsAsync(int days = 30);
        Task<IEnumerable<AuditLog>> GetRecentLogsAsync(int count = 20);
        Task<long> GetLatestLogIdAsync();
        Task<IEnumerable<AuditLog>> GetNewerLogsAsync(long lastLogId, int count = 20);
        Task<ActivityFeedStats> GetActivityFeedStatsAsync();
        Task<byte[]> ExportToCsvAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task CleanupOldLogsAsync(int daysToKeep = 90);
    }
}