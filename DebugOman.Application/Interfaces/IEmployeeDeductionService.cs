using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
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
}