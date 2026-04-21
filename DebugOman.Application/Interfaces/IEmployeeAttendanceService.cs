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

    public class AttendanceSummary
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeCode { get; set; } = string.Empty;
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int LateDays { get; set; }
        public decimal TotalHours { get; set; }
        public decimal OvertimeHours { get; set; }
    }

    public interface IEmployeeCommissionService
    {
        // Commission CRUD
        Task<Commission> AddCommissionAsync(Commission commission);
        Task<Commission> AddOrderCommissionAsync(int employeeId, int orderId, decimal orderAmount);
        Task UpdateCommissionAsync(Commission commission);
        Task DeleteCommissionAsync(int id);

        // Query
        Task<IEnumerable<Commission>> GetEmployeeCommissionsAsync(int employeeId, bool? isPaid = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetEmployeeTotalCommissionAsync(int employeeId, bool? isPaid = null);
        Task<decimal> GetEmployeePendingCommissionAsync(int employeeId);

        // Payment
        Task<bool> MarkCommissionAsPaidAsync(int commissionId, string? paymentReference = null);
        Task<bool> MarkMultipleCommissionsAsPaidAsync(IEnumerable<int> commissionIds, string? paymentReference = null);

        // Reports
        Task<byte[]> ExportCommissionReportAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetTopCommissionEarnersAsync(int count = 10, DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetMonthlyCommissionReportAsync(int employeeId, int year);

        // Calculations
        Task<decimal> CalculateCommissionAsync(decimal amount, decimal rate);
    }
    public interface IEmployeeBonusService
    {
        // Bonus CRUD
        Task<Bonus> AddBonusAsync(Bonus bonus);
        Task UpdateBonusAsync(Bonus bonus);
        Task DeleteBonusAsync(int id);

        // Query
        Task<IEnumerable<Bonus>> GetEmployeeBonusesAsync(int employeeId, bool? isPaid = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetEmployeeTotalBonusesAsync(int employeeId, bool? isPaid = null);

        // Payment
        Task<bool> MarkBonusAsPaidAsync(int bonusId);
        Task<bool> MarkMultipleBonusesAsPaidAsync(IEnumerable<int> bonusIds);

        // Reports
        Task<byte[]> ExportBonusReportAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetTopBonusReceiversAsync(int count = 10, DateTime? fromDate = null, DateTime? toDate = null);

        // Bulk Operations
        Task AddPerformanceBonusAsync(int employeeId, decimal amount, string reason);
        Task AddYearEndBonusAsync(int employeeId, decimal amount);
    }
    public interface IEmployeeDeductionService
    {
        // Deduction CRUD
        Task<Deduction> AddDeductionAsync(Deduction deduction);
        Task UpdateDeductionAsync(Deduction deduction);
        Task DeleteDeductionAsync(int id);

        // Query
        Task<IEnumerable<Deduction>> GetEmployeeDeductionsAsync(int employeeId, bool? isDeducted = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<decimal> GetEmployeeTotalDeductionsAsync(int employeeId, bool? isDeducted = null);

        // Automatic Deductions
        Task<Deduction> AddAbsenceDeductionAsync(int employeeId, int absentDays, decimal dailyRate);
        Task<Deduction> AddLateDeductionAsync(int employeeId, decimal lateMinutes, decimal hourlyRate);
        Task<Deduction> AddLoanDeductionAsync(int employeeId, decimal amount, string reason);
        Task<Deduction> AddTaxDeductionAsync(int employeeId, decimal amount);

        // Reports
        Task<byte[]> ExportDeductionReportAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<Dictionary<string, decimal>> GetTopDeductionsAsync(int count = 10, DateTime? fromDate = null, DateTime? toDate = null);
    }

    public interface IEmployeeSalaryService
    {
        // Salary CRUD
        Task<Salary> GenerateSalaryAsync(int employeeId, int year, int month);
        Task<Salary> GetSalaryAsync(int employeeId, int year, int month);
        Task<IEnumerable<Salary>> GetEmployeeSalariesAsync(int employeeId, int? year = null);
        Task UpdateSalaryAsync(Salary salary);

        // Salary Processing
        Task<Salary> CalculateSalaryAsync(int employeeId, int year, int month);
        Task<Salary> ApproveSalaryAsync(int salaryId, string approvedBy);
        Task<Salary> PaySalaryAsync(int salaryId, string paymentMethod, string? paymentReference = null);

        // Bulk Operations
        Task<IEnumerable<Salary>> GenerateMonthlySalariesAsync(int year, int month);
        Task BulkApproveSalariesAsync(IEnumerable<int> salaryIds, string approvedBy);
        Task BulkPaySalariesAsync(IEnumerable<int> salaryIds, string paymentMethod);

        // Reports
        Task<byte[]> ExportSalaryReportAsync(int year, int month);
        Task<byte[]> ExportEmployeeSalarySlipAsync(int employeeId, int year, int month);
        Task<Dictionary<string, decimal>> GetMonthlyPayrollSummaryAsync(int year, int month);

        // Statistics
        Task<decimal> GetTotalPayrollAsync(int year, int month);
        Task<decimal> GetAverageSalaryAsync();
        Task<Dictionary<string, decimal>> GetTopSalariesAsync(int count = 10);

        // Calculations
        Task<decimal> CalculateNetSalaryAsync(int employeeId, int year, int month);
        Task<SalaryBreakdown> GetSalaryBreakdownAsync(int employeeId, int year, int month);
    }

    public class SalaryBreakdown
    {
        public decimal BaseSalary { get; set; }
        public decimal Commissions { get; set; }
        public decimal Bonuses { get; set; }
        public decimal Overtime { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal Deductions { get; set; }
        public decimal Tax { get; set; }
        public decimal SocialSecurity { get; set; }
        public decimal HealthInsurance { get; set; }
        public decimal NetSalary { get; set; }
    }

}