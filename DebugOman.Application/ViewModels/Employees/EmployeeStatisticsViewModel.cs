namespace DebugOman.Application.ViewModels.Employees
{
    public class EmployeeStatisticsViewModel
    {
        public int TotalEmployees { get; set; }
        public int ActiveEmployees { get; set; }
        public int VerifiedEmployees { get; set; }
        public int InactiveEmployees => TotalEmployees - ActiveEmployees;
        public int UnverifiedEmployees => TotalEmployees - VerifiedEmployees;
        public Dictionary<string, decimal>? TopEarners { get; set; }
        public Dictionary<string, int>? EmployeesByJoinMonth { get; set; }
    }
}