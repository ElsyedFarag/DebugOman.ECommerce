using DebugOman.Domain.Entities;

namespace DebugOman.Application.ViewModels.AuditLogs
{
    public class AuditLogPagedResult
    {
        public IEnumerable<AuditLog> Items { get; set; } = new List<AuditLog>();
        public int TotalCount { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

        public bool HasPreviousPage => PageIndex > 1;
        public bool HasNextPage => PageIndex < TotalPages;

        // إحصائيات إضافية
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
    }
}
