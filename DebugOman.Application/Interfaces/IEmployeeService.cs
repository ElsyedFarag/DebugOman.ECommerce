using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Linq.Expressions;

namespace DebugOman.Application.Interfaces
{
    public interface IEmployeeService
    {
        // Basic CRUD Operations
        Task<Employee> GetByIdAsync(int id);
        Task<IEnumerable<Employee>> GetAllAsync();
        Task<Employee> CreateEmployeeWithUserAsync(Employee employee, string password, string role = "Employee");
        Task UpdateAsync(Employee employee);
        Task DeleteAsync(int id);
        Task SoftDeleteAsync(int id);

        // Query Operations
        Task<IEnumerable<Employee>> GetActiveEmployeesAsync();
        Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm);
        Task<IEnumerable<Employee>> GetEmployeesByJoinDateAsync(DateTime fromDate, DateTime toDate);
        Task<Employee?> GetEmployeeByEmailAsync(string email);
        Task<Employee?> GetEmployeeByPhoneAsync(string phone);
        Task<Employee?> GetEmployeeByUserIdAsync(string identityUserId);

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

        // Bulk Operations
        Task BulkUpdateStatusAsync(IEnumerable<int> employeeIds, bool isActive);
        Task BulkUpdateVerificationAsync(IEnumerable<int> employeeIds, bool isVerified);
        Task BulkDeleteAsync(IEnumerable<int> employeeIds);

        // Export
        Task<byte[]> ExportEmployeesToExcelAsync();

        // Salary Management
        Task UpdateSalaryAsync(int employeeId, decimal newSalary);
        Task UpdateCommissionRateAsync(int employeeId, decimal commissionRate);

        // User Management
        Task<bool> ResetUserPasswordAsync(string userId, string newPassword);
        Task<bool> LockUserAsync(string userId, int days);
        Task<bool> UnlockUserAsync(string userId);
    }
}