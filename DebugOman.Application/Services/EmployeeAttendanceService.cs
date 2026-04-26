using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Attendances;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using System.Text;

namespace DebugOman.Application.Services
{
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




        public async Task<Dictionary<string, int>> GetMonthlyAttendanceSummaryAsync(int employeeId, int year)
        {
            var summary = new Dictionary<string, int>();

            // Initialize all months with zeros
            var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            foreach (var month in months)
            {
                summary[$"{month}_Present"] = 0;
                summary[$"{month}_Absent"] = 0;
                summary[$"{month}_Late"] = 0;
            }

            for (int month = 1; month <= 12; month++)
            {
                try
                {
                    var startDate = new DateTime(year, month, 1);
                    var endDate = startDate.AddMonths(1).AddDays(-1);

                    // Don't process future months
                    if (startDate > DateTime.Now.Date)
                        continue;

                    var attendances = await GetEmployeeAttendancesAsync(employeeId, startDate, endDate);
                    var workingDays = GetWorkingDaysInMonth(year, month);

                    var presentDays = attendances.Count(a => a.Status == AttendanceStatus.Present);
                    var lateDays = attendances.Count(a => a.Status == AttendanceStatus.Late);
                    var absentDays = workingDays - (presentDays + lateDays);

                    var monthName = new DateTime(year, month, 1).ToString("MMM");
                    summary[$"{monthName}_Present"] = presentDays + lateDays;
                    summary[$"{monthName}_Absent"] = absentDays < 0 ? 0 : absentDays;
                    summary[$"{monthName}_Late"] = lateDays;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error getting attendance for month {month}: {ex.Message}");
                }
            }

            return summary;
        }

        public async Task<int> GetAbsentDaysCountAsync(int employeeId, int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            // Don't process future months
            if (startDate > DateTime.Now.Date)
                return 0;

            if (endDate > DateTime.Now.Date)
                endDate = DateTime.Now.Date;

            var attendances = await GetEmployeeAttendancesAsync(employeeId, startDate, endDate);
            var workingDays = GetWorkingDaysInMonth(year, month);

            var presentDays = attendances.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late);
            var absentDays = workingDays - presentDays;

            return absentDays < 0 ? 0 : absentDays;
        }

        public async Task<int> GetLateDaysCountAsync(int employeeId, int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            // Don't process future months
            if (startDate > DateTime.Now.Date)
                return 0;

            if (endDate > DateTime.Now.Date)
                endDate = DateTime.Now.Date;

            var attendances = await GetEmployeeAttendancesAsync(employeeId, startDate, endDate);

            return attendances.Count(a => a.Status == AttendanceStatus.Late);
        }

        public async Task<decimal> GetTotalWorkHoursAsync(int employeeId, DateTime fromDate, DateTime toDate)
        {
            var attendances = await GetEmployeeAttendancesAsync(employeeId, fromDate, toDate);
            return attendances.Sum(a => a.TotalHours);
        }

        private int GetWorkingDaysInMonth(int year, int month)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var workingDays = 0;

            for (int day = 1; day <= daysInMonth; day++)
            {
                var currentDate = new DateTime(year, month, day);
                // Assuming Friday and Saturday are weekends (adjust as needed for your region)
                if (currentDate.DayOfWeek != DayOfWeek.Friday && currentDate.DayOfWeek != DayOfWeek.Saturday)
                {
                    workingDays++;
                }
            }

            return workingDays;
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


    }
}