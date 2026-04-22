using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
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
}