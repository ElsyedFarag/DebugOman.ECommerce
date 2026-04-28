using DebugOman.Application.ViewModels.Employees;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IEmployeeService
    {
        // Basic CRUD Operations
        Task<IEnumerable<Employee>> GetAllAsync();
        Task<EmployeeDetailsViewModel> GetByIdAsync(int id);
        Task<CreateEmployeeViewModel> CreateEmployeeAsync(CreateEmployeeViewModel employee);
        Task UpdateAsync(EditEmployeeViewModel employee);
        Task<EmployeeDetailsViewModel> DeleteAsync(int id);
        Task SoftDeleteAsync(int id);

        // Query Operations
        Task<IEnumerable<Employee>> GetActiveEmployeesAsync();

        // Statistics
        Task<int> GetTotalEmployeesCountAsync();
        Task<int> GetActiveEmployeesCountAsync();
        Task<int> GetVerifiedEmployeesCountAsync();
        Task<Dictionary<string, int>> GetEmployeesByJoinMonthAsync(int year);
        Task<Dictionary<string, decimal>> GetTopEarnersAsync(int count = 10);

        // Validation
        Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null);
        Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null);
        Task<bool> IsUsernameUniqueAsync(string username);
        Task<bool> IsEmployeeCodeUniqueAsync(string employeeCode, int? excludeId = null);

        // Salary Management
        Task UpdateSalaryAsync(int id, decimal baseSalary);
        Task UpdateCommissionRateAsync(int id, decimal commissionRate);

        // Bulk Operations
        Task BulkUpdateStatusAsync(IEnumerable<int> employeeIds, bool isActive);
        Task BulkUpdateVerificationAsync(IEnumerable<int> employeeIds, bool isVerified);
        Task BulkDeleteAsync(IEnumerable<int> employeeIds);

        // Export
        Task<byte[]> ExportEmployeesToExcelAsync();

        // User Management
        Task<bool> ResetUserPasswordAsync(string userId, string newPassword);
        Task<bool> LockUserAsync(string userId, int days);
        Task<bool> UnlockUserAsync(string userId);
    }
}