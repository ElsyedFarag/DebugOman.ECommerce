using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using System.Text;

namespace DebugOman.Application.Services
{
    public class EmployeeDeductionService : IEmployeeDeductionService
    {
        private readonly IRepository<Deduction> _deductionRepository;
        private readonly IEmployeeService _employeeService;
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeDeductionService(
            IRepository<Deduction> deductionRepository,
            IEmployeeService employeeService,
            IUnitOfWork unitOfWork)
        {
            _deductionRepository = deductionRepository;
            _employeeService = employeeService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Deduction> AddDeductionAsync(Deduction deduction)
        {
            var employee = await _employeeService.GetByIdAsync(deduction.EmployeeId);
            if (employee == null || employee.Id == 0)
                throw new Exception("Employee not found");

            deduction.DeductionDate = DateTime.UtcNow;
            deduction.CreatedAt = DateTime.UtcNow;

            await _deductionRepository.AddAsync(deduction);
            await _unitOfWork.SaveChangesAsync();

            return deduction;
        }

        public async Task UpdateDeductionAsync(Deduction deduction)
        {
            var existing = await _deductionRepository.GetByIdAsync(deduction.Id);
            if (existing == null)
                throw new Exception("Deduction record not found");

            existing.Title = deduction.Title;
            existing.Amount = deduction.Amount;
            existing.Reason = deduction.Reason;
            existing.UpdatedAt = DateTime.UtcNow;

            _deductionRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteDeductionAsync(int id)
        {
            var deduction = await _deductionRepository.GetByIdAsync(id);
            if (deduction != null)
            {
                _deductionRepository.Delete(deduction);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Deduction>> GetEmployeeDeductionsAsync(int employeeId, bool? isDeducted = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _deductionRepository.GetAllAsync(
                predicate: d => d.EmployeeId == employeeId,
                orderBy: q => q.OrderByDescending(d => d.DeductionDate),
                asNoTracking: true);

            if (isDeducted.HasValue)
                query = query.Where(d => d.IsDeducted == isDeducted.Value);
            if (fromDate.HasValue)
                query = query.Where(d => d.DeductionDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(d => d.DeductionDate <= toDate.Value);

            return query;
        }

        public async Task<decimal> GetEmployeeTotalDeductionsAsync(int employeeId, bool? isDeducted = null)
        {
            var deductions = await GetEmployeeDeductionsAsync(employeeId, isDeducted);
            return deductions.Sum(d => d.Amount);
        }

        public async Task<Deduction> AddAbsenceDeductionAsync(int employeeId, int absentDays, decimal dailyRate)
        {
            var amount = absentDays * dailyRate;

            var deduction = new Deduction
            {
                EmployeeId = employeeId,
                Type = DeductionType.Absence,
                Title = "Absence Deduction",
                Amount = amount,
                Reason = $"Deduction for {absentDays} days of absence",
                DeductionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            return await AddDeductionAsync(deduction);
        }

        public async Task<Deduction> AddLateDeductionAsync(int employeeId, decimal lateMinutes, decimal hourlyRate)
        {
            var amount = lateMinutes / 60 * hourlyRate;

            var deduction = new Deduction
            {
                EmployeeId = employeeId,
                Type = DeductionType.Late,
                Title = "Late Arrival Deduction",
                Amount = amount,
                Reason = $"Deduction for {lateMinutes} minutes of lateness",
                DeductionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            return await AddDeductionAsync(deduction);
        }

        public async Task<Deduction> AddLoanDeductionAsync(int employeeId, decimal amount, string reason)
        {
            var deduction = new Deduction
            {
                EmployeeId = employeeId,
                Type = DeductionType.Loan,
                Title = "Loan Deduction",
                Amount = amount,
                Reason = reason,
                DeductionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            return await AddDeductionAsync(deduction);
        }

        public async Task<Deduction> AddTaxDeductionAsync(int employeeId, decimal amount)
        {
            var deduction = new Deduction
            {
                EmployeeId = employeeId,
                Type = DeductionType.Tax,
                Title = "Tax Deduction",
                Amount = amount,
                Reason = "Monthly tax deduction",
                DeductionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            return await AddDeductionAsync(deduction);
        }

        public async Task<byte[]> ExportDeductionReportAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var deductions = await GetEmployeeDeductionsAsync(employeeId, null, fromDate, toDate);
            var employee = await _employeeService.GetByIdAsync(employeeId);

            var csv = new StringBuilder();
            csv.AppendLine("Type,Title,Amount,Reason,Date,Status,Approved By");

            foreach (var deduction in deductions)
            {
                csv.AppendLine($"\"{deduction.Type}\",\"{deduction.Title}\",{deduction.Amount:F2},\"{deduction.Reason}\",\"{deduction.DeductionDate:yyyy-MM-dd}\",\"{(deduction.IsDeducted ? "Deducted" : "Pending")}\",\"{deduction.ApprovedBy}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<Dictionary<string, decimal>> GetTopDeductionsAsync(int count = 10, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var employees = await _employeeService.GetAllAsync();
            var deductions = new Dictionary<string, decimal>();

            foreach (var employee in employees)
            {
                var total = await GetEmployeeTotalDeductionsAsync(employee.Id, true);
                if (total > 0)
                    deductions[employee.FullName] = total;
            }

            return deductions.OrderByDescending(x => x.Value).Take(count).ToDictionary(x => x.Key, x => x.Value);
        }
    }
}