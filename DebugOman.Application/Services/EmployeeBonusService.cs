using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using System.Text;

namespace DebugOman.Application.Services
{
    public class EmployeeBonusService : IEmployeeBonusService
    {
        private readonly IRepository<Bonus> _bonusRepository;
        private readonly IEmployeeService _employeeService;
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeBonusService(
            IRepository<Bonus> bonusRepository,
            IEmployeeService employeeService,
            IUnitOfWork unitOfWork)
        {
            _bonusRepository = bonusRepository;
            _employeeService = employeeService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Bonus> AddBonusAsync(Bonus bonus)
        {
            var employee = await _employeeService.GetByIdAsync(bonus.EmployeeId);
            if (employee == null || employee.Id == 0)
                throw new Exception("Employee not found");

            bonus.BonusDate = DateTime.UtcNow;
            bonus.CreatedAt = DateTime.UtcNow;

            await _bonusRepository.AddAsync(bonus);
            await _unitOfWork.SaveChangesAsync();

            return bonus;
        }

        public async Task UpdateBonusAsync(Bonus bonus)
        {
            var existing = await _bonusRepository.GetByIdAsync(bonus.Id);
            if (existing == null)
                throw new Exception("Bonus record not found");

            existing.Title = bonus.Title;
            existing.Amount = bonus.Amount;
            existing.Reason = bonus.Reason;
            existing.UpdatedAt = DateTime.UtcNow;

            _bonusRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteBonusAsync(int id)
        {
            var bonus = await _bonusRepository.GetByIdAsync(id);
            if (bonus != null)
            {
                _bonusRepository.Delete(bonus);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Bonus>> GetEmployeeBonusesAsync(int employeeId, bool? isPaid = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _bonusRepository.GetAllAsync(
                predicate: b => b.EmployeeId == employeeId,
                orderBy: q => q.OrderByDescending(b => b.BonusDate),
                asNoTracking: true);

            if (isPaid.HasValue)
                query = query.Where(b => b.IsPaid == isPaid.Value);
            if (fromDate.HasValue)
                query = query.Where(b => b.BonusDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(b => b.BonusDate <= toDate.Value);

            return query;
        }

        public async Task<decimal> GetEmployeeTotalBonusesAsync(int employeeId, bool? isPaid = null)
        {
            var bonuses = await GetEmployeeBonusesAsync(employeeId, isPaid);
            return bonuses.Sum(b => b.Amount);
        }

        public async Task<bool> MarkBonusAsPaidAsync(int bonusId)
        {
            var bonus = await _bonusRepository.GetByIdAsync(bonusId);
            if (bonus == null)
                return false;

            bonus.IsPaid = true;
            bonus.PaidDate = DateTime.UtcNow;
            bonus.UpdatedAt = DateTime.UtcNow;

            _bonusRepository.Update(bonus);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> MarkMultipleBonusesAsPaidAsync(IEnumerable<int> bonusIds)
        {
            foreach (var id in bonusIds)
            {
                await MarkBonusAsPaidAsync(id);
            }
            return true;
        }

        public async Task<byte[]> ExportBonusReportAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var bonuses = await GetEmployeeBonusesAsync(employeeId, null, fromDate, toDate);
            var employee = await _employeeService.GetByIdAsync(employeeId);

            var csv = new StringBuilder();
            csv.AppendLine("Type,Title,Amount,Reason,Date,Status,Paid Date,Approved By");

            foreach (var bonus in bonuses)
            {
                csv.AppendLine($"\"{bonus.Type}\",\"{bonus.Title}\",{bonus.Amount:F2},\"{bonus.Reason}\",\"{bonus.BonusDate:yyyy-MM-dd}\",\"{(bonus.IsPaid ? "Paid" : "Pending")}\",\"{bonus.PaidDate:yyyy-MM-dd}\",\"{bonus.ApprovedBy}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<Dictionary<string, decimal>> GetTopBonusReceiversAsync(int count = 10, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var employees = await _employeeService.GetAllAsync();
            var bonuses = new Dictionary<string, decimal>();

            foreach (var employee in employees)
            {
                var total = await GetEmployeeTotalBonusesAsync(employee.Id, true);
                if (total > 0)
                    bonuses[employee.FullName] = total;
            }

            return bonuses.OrderByDescending(x => x.Value).Take(count).ToDictionary(x => x.Key, x => x.Value);
        }

        public async Task AddPerformanceBonusAsync(int employeeId, decimal amount, string reason)
        {
            var bonus = new Bonus
            {
                EmployeeId = employeeId,
                Type = BonusType.Performance,
                Title = "Performance Bonus",
                Amount = amount,
                Reason = reason,
                BonusDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            await AddBonusAsync(bonus);
        }

        public async Task AddYearEndBonusAsync(int employeeId, decimal amount)
        {
            var bonus = new Bonus
            {
                EmployeeId = employeeId,
                Type = BonusType.YearEnd,
                Title = "Year End Bonus",
                Amount = amount,
                Reason = "Annual year-end bonus",
                BonusDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            await AddBonusAsync(bonus);
        }
    }
}