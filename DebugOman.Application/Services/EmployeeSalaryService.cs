using DebugOman.Application.DTOs;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{

    public class EmployeeSalaryService : IEmployeeSalaryService
    {
        private readonly IRepository<Salary> _salaryRepository;
        private readonly IEmployeeService _employeeService;
        private readonly IEmployeeAttendanceService _attendanceService;
        private readonly IEmployeeCommissionService _commissionService;
        private readonly IEmployeeBonusService _bonusService;
        private readonly IEmployeeDeductionService _deductionService;
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeSalaryService(
            IRepository<Salary> salaryRepository,
            IEmployeeService employeeService,
            IEmployeeAttendanceService attendanceService,
            IEmployeeCommissionService commissionService,
            IEmployeeBonusService bonusService,
            IEmployeeDeductionService deductionService,
            IUnitOfWork unitOfWork)
        {
            _salaryRepository = salaryRepository;
            _employeeService = employeeService;
            _attendanceService = attendanceService;
            _commissionService = commissionService;
            _bonusService = bonusService;
            _deductionService = deductionService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Salary> GenerateSalaryAsync(int employeeId, int year, int month)
        {
            // Check if salary already exists
            var existingSalary = await GetSalaryAsync(employeeId, year, month);
            if (existingSalary != null && existingSalary.Id > 0)
                throw new Exception($"Salary for {year}/{month} already exists for this employee");

            // Calculate salary
            var salary = await CalculateSalaryAsync(employeeId, year, month);

            // Save salary
            await _salaryRepository.AddAsync(salary);
            await _unitOfWork.SaveChangesAsync();

            return salary;
        }

        public async Task<Salary> CalculateSalaryAsync(int employeeId, int year, int month)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                throw new Exception("Employee not found");

            // Get attendance summary
            var attendanceSummary = await _attendanceService.GetMonthlyAttendanceSummaryAsync(employeeId, year);
            var monthName = new DateTime(year, month, 1).ToString("MMMM");
            var totalWorkDays = DateTime.DaysInMonth(year, month);
            var monthShortName = new DateTime(year, month, 1).ToString("MMM");

            // Calculate overtime - FIXED: Use GetTotalWorkHoursAsync correctly
            var startDate = new DateTime(year, month, 1);
            var endDate = new DateTime(year, month, DateTime.DaysInMonth(year, month));
            var totalWorkHours = await _attendanceService.GetTotalWorkHoursAsync(employeeId, startDate, endDate);

            // Calculate overtime (hours worked beyond 8 hours per day)
            var standardHours = totalWorkDays * 8;
            var overtimeHours = totalWorkHours > standardHours ? totalWorkHours - standardHours : 0;
            var hourlyRate = employee.HourlyRate > 0 ? employee.HourlyRate : employee.BaseSalary / (totalWorkDays * 8);
            decimal overtimeAmount = overtimeHours * (hourlyRate * 1.5m);

            // Get commissions, bonuses, deductions
            var commissions = await _commissionService.GetEmployeeTotalCommissionAsync(employeeId, false);
            var bonuses = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId, false);
            var deductions = await _deductionService.GetEmployeeTotalDeductionsAsync(employeeId, false);

            // FIXED: Get absent days and late days from dictionary using correct keys
            var absentKey = $"{monthShortName}_Absent";
            var lateKey = $"{monthShortName}_Late";
            var presentKey = $"{monthShortName}_Present";

            var absentDays = attendanceSummary.ContainsKey(absentKey) ? attendanceSummary[absentKey] : 0;
            var lateDays = attendanceSummary.ContainsKey(lateKey) ? attendanceSummary[lateKey] : 0;

            // Fallback to direct methods if dictionary doesn't have the keys
            if (absentDays == 0 && lateDays == 0)
            {
                absentDays = await _attendanceService.GetAbsentDaysCountAsync(employeeId, year, month);
                lateDays = await _attendanceService.GetLateDaysCountAsync(employeeId, year, month);
            }

            // Calculate absence deduction
            var dailyRate = employee.BaseSalary / totalWorkDays;
            var absenceDeduction = absentDays * dailyRate;

            // Calculate late deduction (2 hours deduction per late day)
            var lateDeduction = lateDays * (dailyRate / 4); // Quarter day deduction per late day

            // Calculate tax (10% of total earnings)
            var totalEarnings = employee.BaseSalary + commissions + bonuses + overtimeAmount;
            var taxAmount = totalEarnings * 0.10m;

            // Social security (5% of base salary)
            var socialSecurity = employee.BaseSalary * 0.05m;

            // Health insurance (3% of base salary)
            var healthInsurance = employee.BaseSalary * 0.03m;

            var totalDeductions = deductions + absenceDeduction + lateDeduction + taxAmount + socialSecurity + healthInsurance;
            var netSalary = totalEarnings - totalDeductions;

            var salary = new Salary
            {
                EmployeeId = employeeId,
                Year = year,
                Month = month,
                MonthName = monthName,
                BaseSalary = employee.BaseSalary,
                TotalCommissions = commissions,
                TotalBonuses = bonuses,
                OvertimeAmount = overtimeAmount,
                TotalEarnings = totalEarnings,
                TotalDeductions = totalDeductions,
                TaxAmount = taxAmount,
                SocialSecurity = socialSecurity,
                HealthInsurance = healthInsurance,
                AbsenceDeduction = absenceDeduction,
                LateDeduction = lateDeduction,
                NetSalary = netSalary,
                TotalWorkDays = totalWorkDays,
                TotalPresentDays = totalWorkDays - absentDays,
                TotalAbsentDays = absentDays,
                TotalLateDays = lateDays,
                TotalOvertimeHours = (int)overtimeHours,
                Status = SalaryStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            return salary;
        }
        public async Task<Salary?> GetSalaryAsync(int employeeId, int year, int month)
        {
            return await _salaryRepository.FirstOrDefaultAsync(
                predicate: s => s.EmployeeId == employeeId && s.Year == year && s.Month == month,
                asNoTracking: true);
        }

        public async Task<IEnumerable<Salary>> GetEmployeeSalariesAsync(int employeeId, int? year = null)
        {
            var predicate = year.HasValue
                ? (System.Linq.Expressions.Expression<Func<Salary, bool>>)(s => s.EmployeeId == employeeId && s.Year == year.Value)
                : s => s.EmployeeId == employeeId;

            return await _salaryRepository.GetAllAsync(
                predicate: predicate,
                orderBy: q => q.OrderByDescending(s => s.Year).ThenByDescending(s => s.Month),
                asNoTracking: true);
        }

        public async Task UpdateSalaryAsync(Salary salary)
        {
            var existing = await _salaryRepository.GetByIdAsync(salary.Id);
            if (existing == null)
                throw new Exception("Salary record not found");

            existing.Status = salary.Status;
            existing.Notes = salary.Notes;
            existing.UpdatedAt = DateTime.UtcNow;

            _salaryRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<Salary> ApproveSalaryAsync(int salaryId, string approvedBy)
        {
            var salary = await _salaryRepository.GetByIdAsync(salaryId);
            if (salary == null)
                throw new Exception("Salary record not found");

            salary.Status = SalaryStatus.Approved;
            salary.ApprovedBy = approvedBy;
            salary.ApprovedAt = DateTime.UtcNow;
            salary.UpdatedAt = DateTime.UtcNow;

            _salaryRepository.Update(salary);
            await _unitOfWork.SaveChangesAsync();

            return salary;
        }

        public async Task<Salary> PaySalaryAsync(int salaryId, string paymentMethod, string? paymentReference = null)
        {
            var salary = await _salaryRepository.GetByIdAsync(salaryId);
            if (salary == null)
                throw new Exception("Salary record not found");

            salary.Status = SalaryStatus.Paid;
            salary.PaymentDate = DateTime.UtcNow;
            salary.PaymentMethod = paymentMethod;
            salary.PaymentReference = paymentReference;
            salary.UpdatedAt = DateTime.UtcNow;

            _salaryRepository.Update(salary);
            await _unitOfWork.SaveChangesAsync();

            return salary;
        }

        public async Task<IEnumerable<Salary>> GenerateMonthlySalariesAsync(int year, int month)
        {
            var employees = await _employeeService.GetAllAsync();
            var salaries = new List<Salary>();

            foreach (var employee in employees)
            {
                try
                {
                    var salary = await GenerateSalaryAsync(employee.Id, year, month);
                    salaries.Add(salary);
                }
                catch (Exception ex)
                {
                    // Log error but continue with other employees
                    Console.WriteLine($"Error generating salary for employee {employee.Id}: {ex.Message}");
                }
            }

            return salaries;
        }

        public async Task BulkApproveSalariesAsync(IEnumerable<int> salaryIds, string approvedBy)
        {
            foreach (var id in salaryIds)
            {
                await ApproveSalaryAsync(id, approvedBy);
            }
        }

        public async Task BulkPaySalariesAsync(IEnumerable<int> salaryIds, string paymentMethod)
        {
            foreach (var id in salaryIds)
            {
                await PaySalaryAsync(id, paymentMethod);
            }
        }

        public async Task<byte[]> ExportSalaryReportAsync(int year, int month)
        {
            var salaries = await _salaryRepository.GetAllAsync(
                predicate: s => s.Year == year && s.Month == month,
                include: q => q.Include(s => s.Employee),
                orderBy: q => q.OrderBy(s => s.Employee!.FirstName),
                asNoTracking: true);

            var csv = new StringBuilder();
            csv.AppendLine("Employee Name,Employee Code,Base Salary,Commissions,Bonuses,Overtime,Total Earnings,Deductions,Tax,Net Salary,Status,Payment Date");

            foreach (var salary in salaries)
            {
                csv.AppendLine($"\"{salary.Employee?.FullName}\",\"{salary.Employee?.EmployeeCode}\",{salary.BaseSalary:F2},{salary.TotalCommissions:F2},{salary.TotalBonuses:F2},{salary.OvertimeAmount:F2},{salary.TotalEarnings:F2},{salary.TotalDeductions:F2},{salary.TaxAmount:F2},{salary.NetSalary:F2},\"{salary.Status}\",\"{salary.PaymentDate:yyyy-MM-dd}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<byte[]> ExportEmployeeSalarySlipAsync(int employeeId, int year, int month)
        {
            var salary = await GetSalaryAsync(employeeId, year, month);
            if (salary == null)
                throw new Exception("Salary not found");

            var employee = await _employeeService.GetByIdAsync(employeeId);

            var sb = new StringBuilder();
            sb.AppendLine("SALARY SLIP");
            sb.AppendLine($"Employee: {employee?.FullName}");
            sb.AppendLine($"Employee Code: {employee?.EmployeeCode}");
            sb.AppendLine($"Period: {salary.MonthName} {salary.Year}");
            sb.AppendLine("=".PadRight(50, '='));
            sb.AppendLine($"Base Salary: {salary.BaseSalary:C}");
            sb.AppendLine($"Commissions: {salary.TotalCommissions:C}");
            sb.AppendLine($"Bonuses: {salary.TotalBonuses:C}");
            sb.AppendLine($"Overtime: {salary.OvertimeAmount:C}");
            sb.AppendLine($"Total Earnings: {salary.TotalEarnings:C}");
            sb.AppendLine("-".PadRight(50, '-'));
            sb.AppendLine($"Deductions: {salary.TotalDeductions:C}");
            sb.AppendLine($"  - Tax: {salary.TaxAmount:C}");
            sb.AppendLine($"  - Social Security: {salary.SocialSecurity:C}");
            sb.AppendLine($"  - Health Insurance: {salary.HealthInsurance:C}");
            sb.AppendLine($"  - Absence: {salary.AbsenceDeduction:C}");
            sb.AppendLine($"  - Late: {salary.LateDeduction:C}");
            sb.AppendLine("=".PadRight(50, '='));
            sb.AppendLine($"NET SALARY: {salary.NetSalary:C}");
            sb.AppendLine("=".PadRight(50, '='));
            sb.AppendLine($"Status: {salary.Status}");
            sb.AppendLine($"Payment Date: {salary.PaymentDate:yyyy-MM-dd}");

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        public async Task<Dictionary<string, decimal>> GetMonthlyPayrollSummaryAsync(int year, int month)
        {
            var salaries = await _salaryRepository.GetAllAsync(
                predicate: s => s.Year == year && s.Month == month,
                asNoTracking: true);

            var summary = new Dictionary<string, decimal>
            {
                ["Total Payroll"] = salaries.Sum(s => s.NetSalary),
                ["Total Commissions"] = salaries.Sum(s => s.TotalCommissions),
                ["Total Bonuses"] = salaries.Sum(s => s.TotalBonuses),
                ["Total Deductions"] = salaries.Sum(s => s.TotalDeductions),
                ["Total Tax"] = salaries.Sum(s => s.TaxAmount)
            };

            return summary;
        }

        public async Task<decimal> GetTotalPayrollAsync(int year, int month)
        {
            var salaries = await _salaryRepository.GetAllAsync(
                predicate: s => s.Year == year && s.Month == month,
                asNoTracking: true);

            return salaries.Sum(s => s.NetSalary);
        }

        public async Task<decimal> GetAverageSalaryAsync()
        {
            var salaries = await _salaryRepository.GetAllAsync(asNoTracking: true);
            return salaries.Any() ? salaries.Average(s => s.NetSalary) : 0;
        }

        public async Task<Dictionary<string, decimal>> GetTopSalariesAsync(int count = 10)
        {
            var salaries = await _salaryRepository.GetAllAsync(
                include: q => q.Include(s => s.Employee),
                orderBy: q => q.OrderByDescending(s => s.NetSalary),
                asNoTracking: true);

            return salaries.ToDictionary(
                s => s.Employee?.FullName ?? "Unknown",
                s => s.NetSalary);
        }

        public async Task<decimal> CalculateNetSalaryAsync(int employeeId, int year, int month)
        {
            var salary = await CalculateSalaryAsync(employeeId, year, month);
            return salary.NetSalary;
        }

        public async Task<SalaryBreakdown> GetSalaryBreakdownAsync(int employeeId, int year, int month)
        {
            var salary = await CalculateSalaryAsync(employeeId, year, month);

            return new SalaryBreakdown
            {
                BaseSalary = salary.BaseSalary,
                Commissions = salary.TotalCommissions,
                Bonuses = salary.TotalBonuses,
                Overtime = salary.OvertimeAmount,
                TotalEarnings = salary.TotalEarnings,
                Deductions = salary.TotalDeductions,
                Tax = salary.TaxAmount,
                SocialSecurity = salary.SocialSecurity,
                HealthInsurance = salary.HealthInsurance,
                NetSalary = salary.NetSalary
            };
        }
    }
}