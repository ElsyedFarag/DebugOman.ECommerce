using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeeDeductionsController(
        IEmployeeDeductionService deductionService,
        IEmployeeService employeeService,
        IEmployeeAttendanceService attendanceService) : Controller
    {

        // ========================
        // Deduction Views
        // ========================

        public async Task<IActionResult> Index(int? employeeId, bool? isDeducted = null)
        {
            if (!employeeId.HasValue)
            {
                // Show list of employees with deduction summary
                var employees = await employeeService.GetAllAsync();
                var summary = new List<EmployeeDeductionSummary>();

                foreach (var emp in employees)
                {
                    var total = await deductionService.GetEmployeeTotalDeductionsAsync(emp.Id);
                    if (total > 0)
                    {
                        summary.Add(new EmployeeDeductionSummary
                        {
                            EmployeeId = emp.Id,
                            EmployeeName = emp.FullName,
                            TotalDeductions = total
                        });
                    }
                }

                return View("EmployeeList", summary);
            }

            var employee = await employeeService.GetByIdAsync(employeeId.Value);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var deductions = await deductionService.GetEmployeeDeductionsAsync(employeeId.Value, isDeducted);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employee.Id;
            ViewBag.TotalDeductions = await deductionService.GetEmployeeTotalDeductionsAsync(employeeId.Value);
            ViewBag.PendingDeductions = await deductionService.GetEmployeeTotalDeductionsAsync(employeeId.Value, false);
            ViewBag.DeductedAmount = await deductionService.GetEmployeeTotalDeductionsAsync(employeeId.Value, true);
            ViewBag.CurrentFilter = isDeducted;

            return View("Index", deductions);
        }

        public async Task<IActionResult> Details(int id)
        {
            var deductions = await deductionService.GetEmployeeDeductionsAsync(id);
            var employee = await employeeService.GetByIdAsync(id);

            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.TotalDeductions = deductions.Sum(d => d.Amount);
            ViewBag.EmployeeId = id;

            return View(deductions);
        }

        // ========================
        // Deduction Management
        // ========================

        public async Task<IActionResult> Create(int employeeId)
        {
            var employee = await employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.DeductionTypes = Enum.GetValues(typeof(DeductionType));

            return View(new Deduction
            {
                EmployeeId = employeeId,
                DeductionDate = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Deduction deduction)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await deductionService.AddDeductionAsync(deduction);
                    TempData["Success"] = "Deduction added successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = deduction.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await employeeService.GetByIdAsync(deduction.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.DeductionTypes = Enum.GetValues(typeof(DeductionType));

            return View(deduction);
        }

        public async Task<IActionResult> Edit(int id,int empId)
        {
            var deductions = await deductionService.GetEmployeeDeductionsAsync(empId);
            var deduction = deductions.FirstOrDefault(d => d.Id == id);

            if (deduction == null)
                return NotFound();

            var employee = await employeeService.GetByIdAsync(deduction.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.DeductionTypes = Enum.GetValues(typeof(DeductionType));

            return View(deduction);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Deduction deduction)
        {
            if (id != deduction.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await deductionService.UpdateDeductionAsync(deduction);
                    TempData["Success"] = "Deduction updated successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = deduction.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await employeeService.GetByIdAsync(deduction.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.DeductionTypes = Enum.GetValues(typeof(DeductionType));

            return View(deduction);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var deductions = await deductionService.GetEmployeeDeductionsAsync(0);
            var deduction = deductions.FirstOrDefault(d => d.Id == id);

            if (deduction == null)
                return NotFound();

            var employee = await employeeService.GetByIdAsync(deduction.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(deduction);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var deductions = await deductionService.GetEmployeeDeductionsAsync(0);
            var deduction = deductions.FirstOrDefault(d => d.Id == id);

            if (deduction != null)
            {
                var employeeId = deduction.EmployeeId;
                await deductionService.DeleteDeductionAsync(id);
                TempData["Success"] = "Deduction deleted successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }

            return NotFound();
        }

        // ========================
        // Automatic Deductions
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CalculateAbsenceDeduction(int employeeId, int year, int month)
        {
            try
            {
                var employee = await employeeService.GetByIdAsync(employeeId);
                if (employee == null || employee.Id == 0)
                    return Json(new { success = false, message = "Employee not found" });

                var absentDays = await attendanceService.GetAbsentDaysCountAsync(employeeId, year, month);
                var dailyRate = employee.BaseSalary / DateTime.DaysInMonth(year, month);
                var deductionAmount = absentDays * dailyRate;

                if (absentDays > 0)
                {
                    var deduction = await deductionService.AddAbsenceDeductionAsync(employeeId, absentDays, dailyRate);
                    return Json(new
                    {
                        success = true,
                        absentDays = absentDays,
                        deductionAmount = deductionAmount,
                        message = $"Absence deduction of {deductionAmount:C} added for {absentDays} absent days"
                    });
                }
                else
                {
                    return Json(new { success = false, message = "No absent days found for this period" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CalculateLateDeduction(int employeeId, int year, int month)
        {
            try
            {
                var employee = await employeeService.GetByIdAsync(employeeId);
                if (employee == null || employee.Id == 0)
                    return Json(new { success = false, message = "Employee not found" });

                var lateDays = await attendanceService.GetLateDaysCountAsync(employeeId, year, month);
                var hourlyRate = employee.BaseSalary / (20 * 8); // 20 working days * 8 hours
                var deductionAmount = lateDays * hourlyRate * 2; // 2 hours deduction per late day

                if (lateDays > 0)
                {
                    var deduction = await deductionService.AddLateDeductionAsync(employeeId, lateDays * 60, hourlyRate);
                    return Json(new
                    {
                        success = true,
                        lateDays = lateDays,
                        deductionAmount = deductionAmount,
                        message = $"Late deduction of {deductionAmount:C} added for {lateDays} late days"
                    });
                }
                else
                {
                    return Json(new { success = false, message = "No late days found for this period" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLoanDeduction(int employeeId, decimal amount, string reason)
        {
            try
            {
                var deduction = await deductionService.AddLoanDeductionAsync(employeeId, amount, reason);
                return Json(new { success = true, message = "Loan deduction added successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ========================
        // Reports & Export
        // ========================

        public async Task<IActionResult> Report(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var employee = await employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var deductions = await deductionService.GetEmployeeDeductionsAsync(employeeId, null, fromDate, toDate);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employeeId;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.TotalAmount = deductions.Sum(d => d.Amount);

            return View(deductions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var report = await deductionService.ExportDeductionReportAsync(employeeId, fromDate, toDate);
            return File(report, "text/csv", $"Deductions_{employeeId}_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> TopDeductions(int count = 10)
        {
            var topDeductions = await deductionService.GetTopDeductionsAsync(count);
            return View(topDeductions);
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetEmployeeDeductionSummary(int employeeId)
        {
            var total = await deductionService.GetEmployeeTotalDeductionsAsync(employeeId);
            var pending = await deductionService.GetEmployeeTotalDeductionsAsync(employeeId, false);
            var deducted = total - pending;

            return Json(new
            {
                total = total,
                pending = pending,
                deducted = deducted
            });
        }
    }

    // Helper class for employee summary
    public class EmployeeDeductionSummary
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal TotalDeductions { get; set; }
    }
}