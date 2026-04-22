using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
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
}