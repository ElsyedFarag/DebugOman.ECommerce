using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class EmployeeCommissionService : IEmployeeCommissionService
    {
        private readonly IRepository<Commission> _commissionRepository;
        private readonly IEmployeeService _employeeService;
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeCommissionService(
            IRepository<Commission> commissionRepository,
            IEmployeeService employeeService,
            IUnitOfWork unitOfWork)
        {
            _commissionRepository = commissionRepository;
            _employeeService = employeeService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Commission> AddCommissionAsync(Commission commission)
        {
            var employee = await _employeeService.GetByIdAsync(commission.EmployeeId);
            if (employee == null || employee.Id == 0)
                throw new Exception("Employee not found");

            commission.CommissionDate = DateTime.UtcNow;
            commission.CreatedAt = DateTime.UtcNow;

            await _commissionRepository.AddAsync(commission);
            await _unitOfWork.SaveChangesAsync();

            return commission;
        }

        public async Task<Commission> AddOrderCommissionAsync(int employeeId, int orderId, decimal orderAmount)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                throw new Exception("Employee not found");

            var commissionAmount = await CalculateCommissionAsync(orderAmount, employee.CommissionRate);

            var commission = new Commission
            {
                EmployeeId = employeeId,
                OrderId = orderId,
                Type = CommissionType.Order,
                Title = $"Commission for Order #{orderId}",
                BaseAmount = orderAmount,
                Rate = employee.CommissionRate,
                Amount = commissionAmount,
                Description = $"Commission for order #{orderId} at {employee.CommissionRate}% rate",
                CommissionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            await _commissionRepository.AddAsync(commission);
            await _unitOfWork.SaveChangesAsync();

            return commission;
        }

        public async Task UpdateCommissionAsync(Commission commission)
        {
            var existing = await _commissionRepository.GetByIdAsync(commission.Id);
            if (existing == null)
                throw new Exception("Commission record not found");

            existing.Title = commission.Title;
            existing.BaseAmount = commission.BaseAmount;
            existing.Rate = commission.Rate;
            existing.Amount = commission.Amount;
            existing.Description = commission.Description;
            existing.UpdatedAt = DateTime.UtcNow;

            _commissionRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteCommissionAsync(int id)
        {
            var commission = await _commissionRepository.GetByIdAsync(id);
            if (commission != null)
            {
                _commissionRepository.Delete(commission);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Commission>> GetEmployeeCommissionsAsync(int employeeId, bool? isPaid = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _commissionRepository.GetAllAsync(
                predicate: c => c.EmployeeId == employeeId,
                include: q => q.Include(c => c.Order),
                orderBy: q => q.OrderByDescending(c => c.CommissionDate),
                asNoTracking: true);

            if (isPaid.HasValue)
                query = query.Where(c => c.IsPaid == isPaid.Value);
            if (fromDate.HasValue)
                query = query.Where(c => c.CommissionDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(c => c.CommissionDate <= toDate.Value);

            return query;
        }

        public async Task<decimal> GetEmployeeTotalCommissionAsync(int employeeId, bool? isPaid = null)
        {
            var commissions = await GetEmployeeCommissionsAsync(employeeId, isPaid);
            return commissions.Sum(c => c.Amount);
        }

        public async Task<decimal> GetEmployeePendingCommissionAsync(int employeeId)
        {
            return await GetEmployeeTotalCommissionAsync(employeeId, false);
        }

        public async Task<bool> MarkCommissionAsPaidAsync(int commissionId, string? paymentReference = null)
        {
            var commission = await _commissionRepository.GetByIdAsync(commissionId);
            if (commission == null)
                return false;

            commission.IsPaid = true;
            commission.PaidDate = DateTime.UtcNow;
            commission.PaymentReference = paymentReference;
            commission.UpdatedAt = DateTime.UtcNow;

            _commissionRepository.Update(commission);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> MarkMultipleCommissionsAsPaidAsync(IEnumerable<int> commissionIds, string? paymentReference = null)
        {
            foreach (var id in commissionIds)
            {
                await MarkCommissionAsPaidAsync(id, paymentReference);
            }
            return true;
        }

        public async Task<byte[]> ExportCommissionReportAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var commissions = await GetEmployeeCommissionsAsync(employeeId, null, fromDate, toDate);
            var employee = await _employeeService.GetByIdAsync(employeeId);

            var csv = new StringBuilder();
            csv.AppendLine("Order ID,Type,Title,Base Amount,Rate %,Amount,Date,Status,Paid Date,Reference");

            foreach (var commission in commissions)
            {
                csv.AppendLine($"\"{commission.OrderId}\",\"{commission.Type}\",\"{commission.Title}\",{commission.BaseAmount:F2},{commission.Rate:F2},{commission.Amount:F2},\"{commission.CommissionDate:yyyy-MM-dd}\",\"{(commission.IsPaid ? "Paid" : "Pending")}\",\"{commission.PaidDate:yyyy-MM-dd}\",\"{commission.PaymentReference}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<Dictionary<string, decimal>> GetTopCommissionEarnersAsync(int count = 10, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var employees = await _employeeService.GetAllAsync();
            var earnings = new Dictionary<string, decimal>();

            foreach (var employee in employees)
            {
                var total = await GetEmployeeTotalCommissionAsync(employee.Id, true);
                if (total > 0)
                    earnings[employee.FullName] = total;
            }

            return earnings.OrderByDescending(x => x.Value).Take(count).ToDictionary(x => x.Key, x => x.Value);
        }

        public async Task<Dictionary<string, decimal>> GetMonthlyCommissionReportAsync(int employeeId, int year)
        {
            var commissions = await GetEmployeeCommissionsAsync(employeeId);
            var monthlyData = new Dictionary<string, decimal>();
            var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            for (int i = 1; i <= 12; i++)
            {
                var monthlyTotal = commissions
                    .Where(c => c.CommissionDate.Year == year && c.CommissionDate.Month == i && c.IsPaid)
                    .Sum(c => c.Amount);
                monthlyData[months[i - 1]] = monthlyTotal;
            }

            return monthlyData;
        }

        public async Task<decimal> CalculateCommissionAsync(decimal amount, decimal rate)
        {
            return amount * (rate / 100);
        }
    }
}