using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeeAttendanceController : Controller
    {
        private readonly IEmployeeAttendanceService _attendanceService;
        private readonly IEmployeeService _employeeService;

        public EmployeeAttendanceController(
            IEmployeeAttendanceService attendanceService,
            IEmployeeService employeeService)
        {
            _attendanceService = attendanceService;
            _employeeService = employeeService;
        }

        // ========================
        // Attendance Views
        // ========================

        public async Task<IActionResult> Index(int? employeeId, int? year, int? month)
        {
            if (!employeeId.HasValue)
            {
                // Show list of employees with attendance summary
                var employees = await _employeeService.GetAllAsync();
                var currentYear = year ?? DateTime.Now.Year;
                var currentMonth = month ?? DateTime.Now.Month;

                var summary = await _attendanceService.GetAllEmployeesMonthlySummaryAsync(currentYear, currentMonth);

                ViewBag.Year = currentYear;
                ViewBag.Month = currentMonth;
                ViewBag.MonthName = new DateTime(currentYear, currentMonth, 1).ToString("MMMM yyyy");

                return View("EmployeeList", summary);
            }

            var employee = await _employeeService.GetByIdAsync(employeeId.Value);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var currentYear2 = year ?? DateTime.Now.Year;
            var currentMonth2 = month ?? DateTime.Now.Month;

            var startDate = new DateTime(currentYear2, currentMonth2, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var attendances = await _attendanceService.GetEmployeeAttendancesAsync(employeeId.Value, startDate, endDate);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employee.Id;
            ViewBag.Year = currentYear2;
            ViewBag.Month = currentMonth2;
            ViewBag.MonthName = startDate.ToString("MMMM yyyy");
            ViewBag.TotalWorkHours = await _attendanceService.GetTotalWorkHoursAsync(employeeId.Value, startDate, endDate);
            ViewBag.AbsentDays = await _attendanceService.GetAbsentDaysCountAsync(employeeId.Value, currentYear2, currentMonth2);
            ViewBag.LateDays = await _attendanceService.GetLateDaysCountAsync(employeeId.Value, currentYear2, currentMonth2);

            return View("Index", attendances);
        }

        public async Task<IActionResult> Details(int id)
        {
            var attendance = await _attendanceService.GetAttendanceByIdAsync(id);
            if (attendance == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(attendance.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(attendance);
        }

        // ========================
        // Check In/Out Operations
        // ========================

        [HttpPost]
        public async Task<IActionResult> CheckIn(int employeeId)
        {
            try
            {
                var attendance = await _attendanceService.CheckInAsync(employeeId);
                return Json(new
                {
                    success = true,
                    message = "Checked in successfully",
                    time = attendance.CheckInTime.ToString(),
                    date = attendance.Date.ToString("yyyy-MM-dd")
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CheckOut(int employeeId)
        {
            try
            {
                var attendance = await _attendanceService.CheckOutAsync(employeeId);
                return Json(new
                {
                    success = true,
                    message = "Checked out successfully",
                    hours = attendance.TotalHours,
                    overtime = attendance.OvertimeHours
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ========================
        // Manual Attendance Management
        // ========================

        public async Task<IActionResult> Create(int employeeId)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employeeId;

            return View(new Attendance { EmployeeId = employeeId, Date = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Attendance attendance)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _attendanceService.AddManualAttendanceAsync(attendance);
                    TempData["Success"] = "Attendance record added successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = attendance.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await _employeeService.GetByIdAsync(attendance.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(attendance);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var attendance = await _attendanceService.GetAttendanceByIdAsync(id);
            if (attendance == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(attendance.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(attendance);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Attendance attendance)
        {
            if (id != attendance.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _attendanceService.UpdateAttendanceAsync(attendance);
                    TempData["Success"] = "Attendance record updated successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = attendance.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await _employeeService.GetByIdAsync(attendance.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(attendance);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var attendance = await _attendanceService.GetAttendanceByIdAsync(id);
            if (attendance == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(attendance.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(attendance);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var attendance = await _attendanceService.GetAttendanceByIdAsync(id);
            if (attendance != null)
            {
                var employeeId = attendance.EmployeeId;
                await _attendanceService.DeleteAttendanceAsync(id);
                TempData["Success"] = "Attendance record deleted successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }

            return NotFound();
        }

        // ========================
        // Bulk Operations
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkApprove(int[] attendanceIds)
        {
            if (attendanceIds != null && attendanceIds.Any())
            {
                await _attendanceService.BulkApproveAttendanceAsync(attendanceIds, User.Identity?.Name ?? "System");
                TempData["Success"] = $"{attendanceIds.Length} attendance records approved successfully";
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Reports & Export
        // ========================

        public async Task<IActionResult> Report(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var from = fromDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var to = toDate ?? from.AddMonths(1).AddDays(-1);

            var attendances = await _attendanceService.GetEmployeeAttendancesAsync(employeeId, from, to);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.FromDate = from.ToString("yyyy-MM-dd");
            ViewBag.ToDate = to.ToString("yyyy-MM-dd");
            ViewBag.TotalHours = attendances.Sum(a => a.TotalHours);
            ViewBag.OvertimeHours = attendances.Sum(a => a.OvertimeHours);
            ViewBag.PresentDays = attendances.Count(a => a.Status == AttendanceStatus.Present);
            ViewBag.LateDays = attendances.Count(a => a.Status == AttendanceStatus.Late);
            ViewBag.AbsentDays = attendances.Count(a => a.Status == AttendanceStatus.Absent);

            return View(attendances);
        }

        [HttpPost]
        public async Task<IActionResult> Export(int employeeId, DateTime fromDate, DateTime toDate)
        {
            var report = await _attendanceService.ExportAttendanceReportAsync(employeeId, fromDate, toDate);
            return File(report, "text/csv", $"Attendance_{employeeId}_{DateTime.Now:yyyyMMdd}.csv");
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetTodayStatus(int employeeId)
        {
            var todayAttendance = await _attendanceService.GetTodayAttendanceAsync(employeeId);

            return Json(new
            {
                hasCheckedIn = todayAttendance?.CheckInTime.HasValue ?? false,
                hasCheckedOut = todayAttendance?.CheckOutTime.HasValue ?? false,
                checkInTime = todayAttendance?.CheckInTime.ToString(),
                checkOutTime = todayAttendance?.CheckOutTime.ToString(),
                totalHours = todayAttendance?.TotalHours,
                status = todayAttendance?.Status.ToString()
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetMonthlySummary(int employeeId, int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var attendances = await _attendanceService.GetEmployeeAttendancesAsync(employeeId, startDate, endDate);

            return Json(new
            {
                totalHours = attendances.Sum(a => a.TotalHours),
                overtimeHours = attendances.Sum(a => a.OvertimeHours),
                presentDays = attendances.Count(a => a.Status == AttendanceStatus.Present),
                lateDays = attendances.Count(a => a.Status == AttendanceStatus.Late),
                absentDays = attendances.Count(a => a.Status == AttendanceStatus.Absent),
                totalDays = attendances.Count()
            });
        }
    }
}