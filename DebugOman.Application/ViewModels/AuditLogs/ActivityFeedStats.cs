namespace DebugOman.Application.ViewModels.AuditLogs
{
    public class ActivityFeedStats
    {
        public int TotalActivitiesToday { get; set; }
        public int ActivitiesLastHour { get; set; }
        public string MostActiveUser { get; set; } = string.Empty;
        public string MostActiveEntity { get; set; } = string.Empty;
    }
}
