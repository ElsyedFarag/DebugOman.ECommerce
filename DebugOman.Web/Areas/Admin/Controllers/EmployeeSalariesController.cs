using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeeSalariesController : Controller
    {
        private readonly IEmployeeSalaryService _salaryService;
        private readonly IEmployeeService _employeeService;

        public EmployeeSalariesController(
            IEmployeeSalaryService salaryService,
            IEmployeeService employeeService)
        {
            _salaryService = salaryService;
            _employeeService = employeeService;
        }

        // ========================
        // Salary Views
        // ========================

        public async Task<IActionResult> Index(int? employeeId, int? year)
        {
            if (!employeeId.HasValue)
            {
                // Show payroll summary for all employees
                var currentYear = year ?? DateTime.Now.Year;
                var currentMonth = DateTime.Now.Month;

                var payrollSummary = await _salaryService.GetMonthlyPayrollSummaryAsync(currentYear, currentMonth);
                var totalPayroll = await _salaryService.GetTotalPayrollAsync(currentYear, currentMonth);

                ViewBag.Year = currentYear;
                ViewBag.Month = currentMonth;
                ViewBag.MonthName = new DateTime(currentYear, currentMonth, 1).ToString("MMMM yyyy");
                ViewBag.TotalPayroll = totalPayroll;
                ViewBag.PayrollSummary = payrollSummary;

                return View("PayrollSummary");
            }

            var employee = await _employeeService.GetByIdAsync(employeeId.Value);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var salaries = await _salaryService.GetEmployeeSalariesAsync(employeeId.Value, year);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employee.Id;
            ViewBag.Year = year ?? DateTime.Now.Year;

            return View("Index", salaries);
        }

        public async Task<IActionResult> Details(int id)
        {
            var salary = await _salaryService.GetEmployeeSalariesAsync(0);
            var salaryItem = salary.FirstOrDefault(s => s.Id == id);

            if (salaryItem == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(salaryItem.EmployeeId);
            var breakdown = await _salaryService.GetSalaryBreakdownAsync(salaryItem.EmployeeId, salaryItem.Year, salaryItem.Month);

            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.Breakdown = breakdown;

            return View(salaryItem);
        }

        // ========================
        // Salary Generation
        // ========================

        public async Task<IActionResult> Generate(int employeeId, int year, int month)
        {
            try
            {
                var salary = await _salaryService.GenerateSalaryAsync(employeeId, year, month);
                TempData["Success"] = $"Salary for {new DateTime(year, month, 1):MMMM yyyy} generated successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> GenerateMonthly(int year, int month)
        {
            try
            {
                var salaries = await _salaryService.GenerateMonthlySalariesAsync(year, month);
                TempData["Success"] = $"Salaries for {new DateTime(year, month, 1):MMMM yyyy} generated for {salaries.Count()} employees";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Calculate(int employeeId, int year, int month)
        {
            try
            {
                var breakdown = await _salaryService.GetSalaryBreakdownAsync(employeeId, year, month);
                var employee = await _employeeService.GetByIdAsync(employeeId);

                ViewBag.EmployeeName = employee?.FullName;
                ViewBag.Year = year;
                ViewBag.Month = month;
                ViewBag.MonthName = new DateTime(year, month, 1).ToString("MMMM yyyy");

                return View(breakdown);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        // ========================
        // Salary Approval & Payment
        // ========================

        [HttpPost]
        public async Task<IActionResult> Approve(int salaryId, int employeeId)
        {
            try
            {
                await _salaryService.ApproveSalaryAsync(salaryId, User.Identity?.Name ?? "System");
                TempData["Success"] = "Salary approved successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> BulkApprove(int[] salaryIds)
        {
            if (salaryIds != null && salaryIds.Any())
            {
                await _salaryService.BulkApproveSalariesAsync(salaryIds, User.Identity?.Name ?? "System");
                TempData["Success"] = $"{salaryIds.Length} salaries approved successfully";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Pay(int salaryId, int employeeId, string paymentMethod, string? paymentReference = null)
        {
            try
            {
                await _salaryService.PaySalaryAsync(salaryId, paymentMethod, paymentReference);
                TempData["Success"] = "Salary paid successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> BulkPay(int[] salaryIds, string paymentMethod)
        {
            if (salaryIds != null && salaryIds.Any())
            {
                await _salaryService.BulkPaySalariesAsync(salaryIds, paymentMethod);
                TempData["Success"] = $"{salaryIds.Length} salaries paid successfully";
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Reports & Export
        // ========================

        public async Task<IActionResult> Report(int year, int month)
        {
            var payrollSummary = await _salaryService.GetMonthlyPayrollSummaryAsync(year, month);
            var totalPayroll = await _salaryService.GetTotalPayrollAsync(year, month);
            var topSalaries = await _salaryService.GetTopSalariesAsync(10);

            ViewBag.Year = year;
            ViewBag.Month = month;
            ViewBag.MonthName = new DateTime(year, month, 1).ToString("MMMM yyyy");
            ViewBag.TotalPayroll = totalPayroll;
            ViewBag.PayrollSummary = payrollSummary;
            ViewBag.TopSalaries = topSalaries;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Export(int year, int month)
        {
            var report = await _salaryService.ExportSalaryReportAsync(year, month);
            return File(report, "text/csv", $"Payroll_{year}_{month}_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> SalarySlip(int employeeId, int year, int month)
        {
            try
            {
                var slip = await _salaryService.ExportEmployeeSalarySlipAsync(employeeId, year, month);
                return File(slip, "text/plain", $"SalarySlip_{employeeId}_{year}_{month}.txt");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        public async Task<IActionResult> Statistics()
        {
            var averageSalary = await _salaryService.GetAverageSalaryAsync();
            var currentYear = DateTime.Now.Year;
            var currentMonth = DateTime.Now.Month;
            var totalPayroll = await _salaryService.GetTotalPayrollAsync(currentYear, currentMonth);
            var topSalaries = await _salaryService.GetTopSalariesAsync(10);

            ViewBag.AverageSalary = averageSalary;
            ViewBag.TotalPayroll = totalPayroll;
            ViewBag.TopSalaries = topSalaries;
            ViewBag.Year = currentYear;
            ViewBag.Month = currentMonth;

            return View();
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetEmployeeSalarySummary(int employeeId, int year, int month)
        {
            var salary = await _salaryService.GetSalaryAsync(employeeId, year, month);

            if (salary == null)
            {
                return Json(new { exists = false });
            }

            return Json(new
            {
                exists = true,
                baseSalary = salary.BaseSalary,
                totalEarnings = salary.TotalEarnings,
                totalDeductions = salary.TotalDeductions,
                netSalary = salary.NetSalary,
                status = salary.Status.ToString(),
                paymentDate = salary.PaymentDate?.ToString("yyyy-MM-dd")
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetYearlySummary(int employeeId, int year)
        {
            var salaries = await _salaryService.GetEmployeeSalariesAsync(employeeId, year);

            var summary = new
            {
                totalEarnings = salaries.Sum(s => s.TotalEarnings),
                totalDeductions = salaries.Sum(s => s.TotalDeductions),
                totalNet = salaries.Sum(s => s.NetSalary),
                averageNet = salaries.Any() ? salaries.Average(s => s.NetSalary) : 0,
                monthsCount = salaries.Count()
            };

            return Json(summary);
        }

        [HttpGet]
        public async Task<IActionResult> GetPendingSalaries()
        {
            var employees = await _employeeService.GetAllAsync();
            var pendingSalaries = new List<object>();

            foreach (var employee in employees)
            {
                var currentYear = DateTime.Now.Year;
                var currentMonth = DateTime.Now.Month;
                var salary = await _salaryService.GetSalaryAsync(employee.Id, currentYear, currentMonth);

                if (salary != null && salary.Status == SalaryStatus.Pending)
                {
                    pendingSalaries.Add(new
                    {
                        employeeId = employee.Id,
                        employeeName = employee.FullName,
                        netSalary = salary.NetSalary,
                        month = new DateTime(currentYear, currentMonth, 1).ToString("MMMM yyyy")
                    });
                }
            }

            return Json(pendingSalaries);
        }
    }
}