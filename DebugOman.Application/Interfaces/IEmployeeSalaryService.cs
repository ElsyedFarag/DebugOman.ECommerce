using DebugOman.Application.DTOs;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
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
}