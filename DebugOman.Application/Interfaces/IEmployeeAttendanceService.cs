using DebugOman.Application.ViewModels.Attendances;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IEmployeeAttendanceService
    {
        // Attendance CRUD
        Task<Attendance> CheckInAsync(int employeeId, string? notes = null);
        Task<Attendance> CheckOutAsync(int employeeId, string? notes = null);
        Task<Attendance> AddManualAttendanceAsync(Attendance attendance);
        Task UpdateAttendanceAsync(Attendance attendance);
        Task DeleteAttendanceAsync(int id);

        // Query
        Task<IEnumerable<Attendance>> GetEmployeeAttendancesAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<Attendance?> GetTodayAttendanceAsync(int employeeId);
        Task<Attendance?> GetAttendanceByIdAsync(int id);

        // Statistics
        Task<decimal> GetTotalWorkHoursAsync(int employeeId, DateTime fromDate, DateTime toDate);
        Task<int> GetAbsentDaysCountAsync(int employeeId, int year, int month);
        Task<int> GetLateDaysCountAsync(int employeeId, int year, int month);
        Task<Dictionary<string, int>> GetMonthlyAttendanceSummaryAsync(int employeeId, int year);
        // Reports
        Task<byte[]> ExportAttendanceReportAsync(int employeeId, DateTime fromDate, DateTime toDate);
        Task<Dictionary<int, AttendanceSummary>> GetAllEmployeesMonthlySummaryAsync(int year, int month);

        // Bulk Operations
        Task BulkApproveAttendanceAsync(IEnumerable<int> attendanceIds, string approvedBy);
        Task ProcessMonthlyAttendanceAsync(int year, int month);
    }
}