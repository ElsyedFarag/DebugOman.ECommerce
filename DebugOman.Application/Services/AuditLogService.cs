using System.Text;
using System.Text.Json;
using DebugOman.Application.Helpers.Builders;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.AuditLogs;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.Services
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditLogService(
            IUnitOfWork unitOfWork,
            IHttpContextAccessor httpContextAccessor)
        {
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
        }

        private string GetIpAddress()
        {
            var context = _httpContextAccessor.HttpContext;
            return context?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        private string GetUserAgent()
        {
            return _httpContextAccessor.HttpContext?.Request.Headers["User-Agent"].ToString() ?? "Unknown";
        }


        public async Task<AuditLogPagedResult> GetPagedAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? actionType = null,
            string? entity = null,
            string? userId = null,
            int pageIndex = 1,
            int pageSize = 20)
        {
            var repository = _unitOfWork.Repository<AuditLog>();

            // بناء الشرط الديناميكي (Dynamic Predicate)
            var predicate = PredicateBuilder.True<AuditLog>();

            if (fromDate.HasValue)
                predicate = predicate.And(x => x.CreatedAt.Date >= fromDate.Value.Date);

            if (toDate.HasValue)
                predicate = predicate.And(x => x.CreatedAt.Date <= toDate.Value.Date);

            if (!string.IsNullOrEmpty(actionType))
                predicate = predicate.And(x => x.Action == actionType);

            if (!string.IsNullOrEmpty(entity))
                predicate = predicate.And(x => x.Entity == entity);

            if (!string.IsNullOrEmpty(userId))
                predicate = predicate.And(x => x.UserId == userId);

            var totalCount = await repository.CountAsync(predicate);

            var items = await repository.GetAllAsync(
                predicate: predicate,
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                skip: (pageIndex - 1) * pageSize,
                take: pageSize,
                asNoTracking: true
            );

            var allFiltered = await repository.GetAllAsync(predicate: predicate, asNoTracking: true);
            var successCount = allFiltered.Count(x => x.IsSuccess);
            var failedCount = allFiltered.Count(x => !x.IsSuccess);

            return new AuditLogPagedResult
            {
                Items = items,
                TotalCount = totalCount,
                PageIndex = pageIndex,
                PageSize = pageSize,
                SuccessCount = successCount,
                FailedCount = failedCount
            };
        }

        public async Task<IEnumerable<string>> GetDistinctActionsAsync()
        {
            var repository = _unitOfWork.Repository<AuditLog>();
            var logs = await repository.GetAllAsync(asNoTracking: true);
            return logs.Select(x => x.Action).Distinct().OrderBy(x => x).ToList();
        }

        public async Task<IEnumerable<string>> GetDistinctEntitiesAsync()
        {
            var repository = _unitOfWork.Repository<AuditLog>();
            var logs = await repository.GetAllAsync(asNoTracking: true);
            return logs.Select(x => x.Entity).Distinct().OrderBy(x => x).ToList();
        }

        public async Task<int> GetFilteredCountAsync(DateTime? fromDate, DateTime? toDate, string? actionType, string? entity, string? userId)
        {
            var result = await GetPagedAsync(fromDate, toDate, actionType, entity, userId, 1, int.MaxValue);
            return result.TotalCount;
        }
        public async Task LogAsync(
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
     string? errorMessage = null)
        {
            // Truncate description to maximum allowed length (e.g., 500 characters)
            const int maxDescriptionLength = 500;
            if (!string.IsNullOrEmpty(description) && description.Length > maxDescriptionLength)
            {
                description = description.Substring(0, maxDescriptionLength - 3) + "...";
            }

            // Also truncate error messages
            const int maxErrorMessageLength = 500;
            if (!string.IsNullOrEmpty(errorMessage) && errorMessage.Length > maxErrorMessageLength)
            {
                errorMessage = errorMessage.Substring(0, maxErrorMessageLength - 3) + "...";
            }

            var auditLog = new AuditLog
            {
                UserId = userId,
                UserName = userName,
                Action = action,
                Entity = entity,
                EntityId = entityId,
                Description = description,
                OldValues = oldValues,
                NewValues = newValues,
                IpAddress = GetIpAddress(),
                UserAgent = GetUserAgent(),
                Controller = controller,
                ActionMethod = actionMethod,
                IsSuccess = isSuccess,
                ErrorMessage = errorMessage,
                ActionType = GetActionType(action),
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<AuditLog>().AddAsync(auditLog);
            await _unitOfWork.SaveChangesAsync();
        }

        private string GetActionType(string action)
        {
            return action switch
            {
                "Create" => "Create",
                "Update" => "Update",
                "Delete" => "Delete",
                "View" => "View",
                "Login" => "Login",
                "Logout" => "Logout",
                "Export" => "Export",
                "Import" => "Import",
                "Approve" => "Approve",
                "Pay" => "Pay",
                "Generate" => "Generate",
                _ => "Other"
            };
        }

        public async Task LogCreateAsync<T>(T entity, string userId, string userName, string entityName, string? entityId = null)
        {
            var newValues = JsonSerializer.Serialize(entity, new JsonSerializerOptions { WriteIndented = true });
            await LogAsync(
                userId, userName, "Create", entityName, entityId,
                $"Created new {entityName}", null, newValues
            );
        }

        public async Task LogUpdateAsync<T>(T oldEntity, T newEntity, string userId, string userName, string entityName, string entityId)
        {
            var oldValues = JsonSerializer.Serialize(oldEntity, new JsonSerializerOptions { WriteIndented = true });
            var newValues = JsonSerializer.Serialize(newEntity, new JsonSerializerOptions { WriteIndented = true });
            await LogAsync(
                userId, userName, "Update", entityName, entityId,
                $"Updated {entityName}", oldValues, newValues
            );
        }

        public async Task LogDeleteAsync<T>(T entity, string userId, string userName, string entityName, string entityId)
        {
            var oldValues = JsonSerializer.Serialize(entity, new JsonSerializerOptions { WriteIndented = true });
            await LogAsync(
                userId, userName, "Delete", entityName, entityId,
                $"Deleted {entityName}", oldValues, null
            );
        }

        public async Task LogViewAsync(string userId, string userName, string entity, string? entityId = null)
        {
            await LogAsync(
                userId, userName, "View", entity, entityId,
                $"Viewed {entity}" + (entityId != null ? $" (ID: {entityId})" : "")
            );
        }

        public async Task LogExportAsync(string userId, string userName, string entity, string format = "CSV")
        {
            await LogAsync(
                userId, userName, "Export", entity, null,
                $"Exported {entity} to {format} format"
            );
        }

        public async Task LogApproveAsync(string userId, string userName, string entity, string entityId, string? description = null)
        {
            await LogAsync(
                userId, userName, "Approve", entity, entityId,
                description ?? $"Approved {entity} (ID: {entityId})"
            );
        }

        public async Task LogPayAsync(string userId, string userName, string entity, string entityId, decimal amount)
        {
            await LogAsync(
                userId, userName, "Pay", entity, entityId,
                $"Paid {amount:C} for {entity} (ID: {entityId})"
            );
        }

        public async Task<IEnumerable<AuditLog>> GetAllAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                asNoTracking: true
            );

            if (fromDate.HasValue)
                query = query.Where(x => x.CreatedAt.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(x => x.CreatedAt.Date <= toDate.Value.Date);

            return query;
        }

        public async Task<IEnumerable<AuditLog>> GetByUserAsync(string userId)
        {
            return await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                predicate: x => x.UserId == userId,
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                asNoTracking: true
            );
        }

        public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entity, string? entityId = null)
        {
            var query = await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                predicate: x => x.Entity == entity,
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                asNoTracking: true
            );

            if (!string.IsNullOrEmpty(entityId))
                query = query.Where(x => x.EntityId == entityId);

            return query;
        }

        public async Task<IEnumerable<AuditLog>> GetByActionAsync(string action)
        {
            return await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                predicate: x => x.Action == action,
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                asNoTracking: true
            );
        }

        public async Task<AuditLog?> GetByIdAsync(long id)
        {
            return await _unitOfWork.Repository<AuditLog>().GetByIdAsync(id);
        }

        public async Task<int> GetCountAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var logs = await GetAllAsync(fromDate, toDate);
            return logs.Count();
        }

        public async Task<Dictionary<string, int>> GetActionStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var logs = await GetAllAsync(fromDate, toDate);
            return logs
                .GroupBy(x => x.Action)
                .ToDictionary(x => x.Key, x => x.Count());
        }

        public async Task<Dictionary<string, int>> GetEntityStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var logs = await GetAllAsync(fromDate, toDate);
            return logs
                .GroupBy(x => x.Entity)
                .ToDictionary(x => x.Key, x => x.Count());
        }

        public async Task<Dictionary<string, int>> GetUserActivityStatisticsAsync(int days = 30)
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);
            var logs = await GetAllAsync(fromDate, null);
            return logs
                .GroupBy(x => x.UserName ?? "Unknown")
                .ToDictionary(x => x.Key, x => x.Count())
                .OrderByDescending(x => x.Value)
                .ToDictionary(x => x.Key, x => x.Value);
        }

        public async Task<byte[]> ExportToCsvAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var logs = await GetAllAsync(fromDate, toDate);

            var csv = new StringBuilder();
            csv.AppendLine("Date,User,Action,Entity,Entity ID,Description,IP Address,Status");

            foreach (var log in logs)
            {
                csv.AppendLine($"\"{log.CreatedAt:yyyy-MM-dd HH:mm:ss}\",\"{log.UserName}\",\"{log.Action}\",\"{log.Entity}\",\"{log.EntityId}\",\"{log.Description}\",\"{log.IpAddress}\",\"{(log.IsSuccess ? "Success" : "Failed")}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task CleanupOldLogsAsync(int daysToKeep = 90)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
            var oldLogs = await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                predicate: x => x.CreatedAt < cutoffDate,
                asNoTracking: false
            );

            foreach (var log in oldLogs)
            {
                _unitOfWork.Repository<AuditLog>().Delete(log);
            }

            await _unitOfWork.SaveChangesAsync();
        }


        // أضف هذه الدوال إلى AuditLogService

        public async Task<IEnumerable<AuditLog>> GetRecentLogsAsync(int count = 20)
        {
            return await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                asNoTracking: true,
                take: count
            );
        }

        public async Task<long> GetLatestLogIdAsync()
        {
            var logs = await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                orderBy: q => q.OrderByDescending(x => x.Id),
                asNoTracking: true,
                take: 1
            );
            return logs.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IEnumerable<AuditLog>> GetNewerLogsAsync(long lastLogId, int count = 20)
        {
            return await _unitOfWork.Repository<AuditLog>().GetAllAsync(
                predicate: x => x.Id > lastLogId,
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                asNoTracking: true,
                take: count
            );
        }

        public async Task<ActivityFeedStats> GetActivityFeedStatsAsync()
        {
            var today = DateTime.UtcNow.Date;
            var lastHour = DateTime.UtcNow.AddHours(-1);

            return new ActivityFeedStats
            {
                TotalActivitiesToday = await _unitOfWork.Repository<AuditLog>().CountAsync(x => x.CreatedAt >= today),
                ActivitiesLastHour = await _unitOfWork.Repository<AuditLog>().CountAsync(x => x.CreatedAt >= lastHour),
                MostActiveUser = await GetMostActiveUserAsync(),
                MostActiveEntity = await GetMostActiveEntityAsync()
            };
        }

        private async Task<string> GetMostActiveUserAsync()
        {
            var logs = await _unitOfWork.Repository<AuditLog>().GetAllAsync(asNoTracking: true);
            return logs.GroupBy(x => x.UserName)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key ?? "Unknown")
                .FirstOrDefault() ?? "None";
        }

        private async Task<string> GetMostActiveEntityAsync()
        {
            var logs = await _unitOfWork.Repository<AuditLog>().GetAllAsync(asNoTracking: true);
            return logs.GroupBy(x => x.Entity)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault() ?? "None";
        }


    }
}