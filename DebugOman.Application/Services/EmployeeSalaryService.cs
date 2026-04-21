using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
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

            // Calculate overtime
            var totalOvertimeHours = await _attendanceService.GetTotalWorkHoursAsync(employeeId,
                new DateTime(year, month, 1),
                new DateTime(year, month, DateTime.DaysInMonth(year, month)));

            decimal overtimeAmount = totalOvertimeHours * (employee.HourlyRate * 1.5m);

            // Get commissions
            var commissions = await _commissionService.GetEmployeeTotalCommissionAsync(employeeId, false);
            var bonuses = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId, false);
            var deductions = await _deductionService.GetEmployeeTotalDeductionsAsync(employeeId, false);

            // Calculate absence deduction
            var absentDays = attendanceSummary["Absent"];
            var absenceDeduction = absentDays * (employee.BaseSalary / totalWorkDays);

            // Calculate late deduction
            var lateDays = attendanceSummary["Late"];
            var lateDeduction = lateDays * (employee.BaseSalary / totalWorkDays * 0.5m);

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
                TotalOvertimeHours = (int)totalOvertimeHours,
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

    public class EmployeeAttendanceService : IEmployeeAttendanceService
    {
        private readonly IRepository<Attendance> _attendanceRepository;
        private readonly IEmployeeService _employeeService;
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeAttendanceService(
            IRepository<Attendance> attendanceRepository,
            IEmployeeService employeeService,
            IUnitOfWork unitOfWork)
        {
            _attendanceRepository = attendanceRepository;
            _employeeService = employeeService;
            _unitOfWork = unitOfWork;
        }

        public async Task<Attendance> CheckInAsync(int employeeId, string? notes = null)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                throw new Exception("Employee not found");

            // Check if already checked in today
            var todayAttendance = await GetTodayAttendanceAsync(employeeId);
            if (todayAttendance != null && todayAttendance.CheckInTime.HasValue)
                throw new Exception("Employee already checked in today");

            var now = DateTime.UtcNow;
            var checkInTime = now.TimeOfDay;

            // Check if late (after 9:00 AM)
            var lateThreshold = new TimeSpan(9, 0, 0);
            var isLate = checkInTime > lateThreshold;
            var lateMinutes = isLate ? (checkInTime - lateThreshold).TotalMinutes : 0;

            var attendance = new Attendance
            {
                EmployeeId = employeeId,
                Date = now.Date,
                CheckInTime = checkInTime,
                Status = isLate ? AttendanceStatus.Late : AttendanceStatus.Present,
                LateMinutes = (decimal)lateMinutes,
                Notes = notes,
                CreatedAt = now
            };

            await _attendanceRepository.AddAsync(attendance);
            await _unitOfWork.SaveChangesAsync();

            return attendance;
        }

        public async Task<Attendance> CheckOutAsync(int employeeId, string? notes = null)
        {
            var attendance = await GetTodayAttendanceAsync(employeeId);
            if (attendance == null)
                throw new Exception("No check-in record found for today");

            if (attendance.CheckOutTime.HasValue)
                throw new Exception("Already checked out today");

            var now = DateTime.UtcNow;
            var checkOutTime = now.TimeOfDay;

            // Calculate total hours
            if (attendance.CheckInTime.HasValue)
            {
                var totalHours = (checkOutTime - attendance.CheckInTime.Value).TotalHours;
                attendance.TotalHours = (decimal)totalHours;

                // Calculate overtime (after 5:00 PM)
                var overtimeThreshold = new TimeSpan(17, 0, 0);
                if (checkOutTime > overtimeThreshold)
                {
                    attendance.OvertimeHours = (decimal)(checkOutTime - overtimeThreshold).TotalHours;
                }
            }

            attendance.CheckOutTime = checkOutTime;
            attendance.Notes = notes ?? attendance.Notes;
            attendance.UpdatedAt = now;

            _attendanceRepository.Update(attendance);
            await _unitOfWork.SaveChangesAsync();

            return attendance;
        }

        public async Task<Attendance> AddManualAttendanceAsync(Attendance attendance)
        {
            attendance.CreatedAt = DateTime.UtcNow;

            await _attendanceRepository.AddAsync(attendance);
            await _unitOfWork.SaveChangesAsync();

            return attendance;
        }

        public async Task UpdateAttendanceAsync(Attendance attendance)
        {
            var existing = await _attendanceRepository.GetByIdAsync(attendance.Id);
            if (existing == null)
                throw new Exception("Attendance record not found");

            existing.CheckInTime = attendance.CheckInTime;
            existing.CheckOutTime = attendance.CheckOutTime;
            existing.TotalHours = attendance.TotalHours;
            existing.OvertimeHours = attendance.OvertimeHours;
            existing.LateMinutes = attendance.LateMinutes;
            existing.EarlyLeaveMinutes = attendance.EarlyLeaveMinutes;
            existing.Status = attendance.Status;
            existing.Notes = attendance.Notes;
            existing.UpdatedAt = DateTime.UtcNow;

            _attendanceRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAttendanceAsync(int id)
        {
            var attendance = await _attendanceRepository.GetByIdAsync(id);
            if (attendance != null)
            {
                _attendanceRepository.Delete(attendance);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Attendance>> GetEmployeeAttendancesAsync(int employeeId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = await _attendanceRepository.GetAllAsync(
                predicate: a => a.EmployeeId == employeeId,
                orderBy: q => q.OrderByDescending(a => a.Date),
                asNoTracking: true);

            if (fromDate.HasValue)
                query = query.Where(a => a.Date >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(a => a.Date <= toDate.Value);

            return query;
        }

        public async Task<Attendance?> GetTodayAttendanceAsync(int employeeId)
        {
            var today = DateTime.UtcNow.Date;
            return await _attendanceRepository.FirstOrDefaultAsync(
                predicate: a => a.EmployeeId == employeeId && a.Date == today,
                asNoTracking: true);
        }

        public async Task<Attendance?> GetAttendanceByIdAsync(int id)
        {
            return await _attendanceRepository.GetByIdAsync(id);
        }

        public async Task<decimal> GetTotalWorkHoursAsync(int employeeId, DateTime fromDate, DateTime toDate)
        {
            var attendances = await GetEmployeeAttendancesAsync(employeeId, fromDate, toDate);
            return attendances.Sum(a => a.TotalHours);
        }

        public async Task<int> GetAbsentDaysCountAsync(int employeeId, int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var attendances = await GetEmployeeAttendancesAsync(employeeId, startDate, endDate);
            var workingDays = GetWorkingDaysInMonth(year, month);

            var presentDays = attendances.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late);

            return workingDays - presentDays;
        }

        public async Task<int> GetLateDaysCountAsync(int employeeId, int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var attendances = await GetEmployeeAttendancesAsync(employeeId, startDate, endDate);

            return attendances.Count(a => a.Status == AttendanceStatus.Late);
        }

        public async Task<Dictionary<string, int>> GetMonthlyAttendanceSummaryAsync(int employeeId, int year)
        {
            var summary = new Dictionary<string, int>();

            for (int month = 1; month <= 12; month++)
            {
                var absentDays = await GetAbsentDaysCountAsync(employeeId, year, month);
                var lateDays = await GetLateDaysCountAsync(employeeId, year, month);

                var monthName = new DateTime(year, month, 1).ToString("MMM");
                summary[$"{monthName}_Present"] = GetWorkingDaysInMonth(year, month) - absentDays;
                summary[$"{monthName}_Absent"] = absentDays;
                summary[$"{monthName}_Late"] = lateDays;
            }

            return summary;
        }

        public async Task<byte[]> ExportAttendanceReportAsync(int employeeId, DateTime fromDate, DateTime toDate)
        {
            var attendances = await GetEmployeeAttendancesAsync(employeeId, fromDate, toDate);
            var employee = await _employeeService.GetByIdAsync(employeeId);

            var csv = new StringBuilder();
            csv.AppendLine("Date,Check In,Check Out,Total Hours,Overtime Hours,Status,Late Minutes,Notes");

            foreach (var attendance in attendances)
            {
                csv.AppendLine($"\"{attendance.Date:yyyy-MM-dd}\",\"{attendance.CheckInTime}\",\"{attendance.CheckOutTime}\",{attendance.TotalHours:F2},{attendance.OvertimeHours:F2},\"{attendance.Status}\",{attendance.LateMinutes:F2},\"{attendance.Notes}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        public async Task<Dictionary<int, AttendanceSummary>> GetAllEmployeesMonthlySummaryAsync(int year, int month)
        {
            var employees = await _employeeService.GetAllAsync();
            var summary = new Dictionary<int, AttendanceSummary>();

            foreach (var employee in employees)
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);
                var attendances = await GetEmployeeAttendancesAsync(employee.Id, startDate, endDate);

                var workingDays = GetWorkingDaysInMonth(year, month);
                var presentDays = attendances.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late);
                var absentDays = workingDays - presentDays;
                var lateDays = attendances.Count(a => a.Status == AttendanceStatus.Late);
                var totalHours = attendances.Sum(a => a.TotalHours);
                var overtimeHours = attendances.Sum(a => a.OvertimeHours);

                summary[employee.Id] = new AttendanceSummary
                {
                    EmployeeId = employee.Id,
                    EmployeeName = employee.FullName,
                    PresentDays = presentDays,
                    AbsentDays = absentDays,
                    LateDays = lateDays,
                    TotalHours = totalHours,
                    OvertimeHours = overtimeHours
                };
            }

            return summary;
        }

        public async Task BulkApproveAttendanceAsync(IEnumerable<int> attendanceIds, string approvedBy)
        {
            foreach (var id in attendanceIds)
            {
                var attendance = await _attendanceRepository.GetByIdAsync(id);
                if (attendance != null)
                {
                    attendance.IsApproved = true;
                    attendance.ApprovedBy = approvedBy;
                    attendance.ApprovedAt = DateTime.UtcNow;
                    _attendanceRepository.Update(attendance);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task ProcessMonthlyAttendanceAsync(int year, int month)
        {
            var employees = await _employeeService.GetAllAsync();
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            foreach (var employee in employees)
            {
                var attendances = await GetEmployeeAttendancesAsync(employee.Id, startDate, endDate);
                var workingDays = GetWorkingDaysInMonth(year, month);
                var presentDays = attendances.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late);

                // Auto-mark absent days
                for (int day = 1; day <= workingDays; day++)
                {
                    var currentDate = new DateTime(year, month, day);
                    if (currentDate.DayOfWeek != DayOfWeek.Friday && currentDate.DayOfWeek != DayOfWeek.Saturday) // Weekend check
                    {
                        var exists = attendances.Any(a => a.Date == currentDate);
                        if (!exists)
                        {
                            var attendance = new Attendance
                            {
                                EmployeeId = employee.Id,
                                Date = currentDate,
                                Status = AttendanceStatus.Absent,
                                CreatedAt = DateTime.UtcNow
                            };
                            await _attendanceRepository.AddAsync(attendance);
                        }
                    }
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        private int GetWorkingDaysInMonth(int year, int month)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var workingDays = 0;

            for (int day = 1; day <= daysInMonth; day++)
            {
                var currentDate = new DateTime(year, month, day);
                if (currentDate.DayOfWeek != DayOfWeek.Friday && currentDate.DayOfWeek != DayOfWeek.Saturday)
                {
                    workingDays++;
                }
            }

            return workingDays;
        }
    }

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
            var amount = (lateMinutes / 60) * hourlyRate;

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