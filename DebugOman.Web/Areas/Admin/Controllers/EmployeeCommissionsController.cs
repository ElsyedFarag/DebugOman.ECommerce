using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeeCommissionsController : Controller
    {
        private readonly IEmployeeCommissionService _commissionService;
        private readonly IEmployeeService _employeeService;

        public EmployeeCommissionsController(
            IEmployeeCommissionService commissionService,
            IEmployeeService employeeService)
        {
            _commissionService = commissionService;
            _employeeService = employeeService;
        }

        // ========================
        // Commission Views
        // ========================

        public async Task<IActionResult> Index(int? employeeId, bool? isPaid = null)
        {
            if (!employeeId.HasValue)
            {
                // Show list of employees with commission summary
                var employees = await _employeeService.GetAllAsync();
                var summary = new List<EmployeeCommissionSummary>();

                foreach (var emp in employees)
                {
                    var total = await _commissionService.GetEmployeeTotalCommissionAsync(emp.Id);
                    if (total > 0)
                    {
                        summary.Add(new EmployeeCommissionSummary
                        {
                            EmployeeId = emp.Id,
                            EmployeeName = emp.FullName,
                            TotalCommission = total
                        });
                    }
                }

                return View("EmployeeList", summary);
            }

            var employee = await _employeeService.GetByIdAsync(employeeId.Value);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var commissions = await _commissionService.GetEmployeeCommissionsAsync(employeeId.Value, isPaid);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employee.Id;
            ViewBag.TotalCommission = await _commissionService.GetEmployeeTotalCommissionAsync(employeeId.Value);
            ViewBag.PendingCommission = await _commissionService.GetEmployeePendingCommissionAsync(employeeId.Value);
            ViewBag.PaidCommission = await _commissionService.GetEmployeeTotalCommissionAsync(employeeId.Value, true);
            ViewBag.CurrentFilter = isPaid;

            return View("Index", commissions);
        }

        public async Task<IActionResult> Details(int id)
        {
            var commissions = await _commissionService.GetEmployeeCommissionsAsync(id);
            var employee = await _employeeService.GetByIdAsync(id);

            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.TotalCommission = commissions.Sum(c => c.Amount);
            ViewBag.EmployeeId = id;

            return View(commissions);
        }

        // ========================
        // Commission Management
        // ========================

        public async Task<IActionResult> Create(int employeeId)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeRate = employee.CommissionRate;

            return View(new Commission
            {
                EmployeeId = employeeId,
                CommissionDate = DateTime.Today,
                Rate = employee.CommissionRate
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Commission commission)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Calculate amount if not set
                    if (commission.Amount == 0 && commission.BaseAmount > 0)
                    {
                        commission.Amount = await _commissionService.CalculateCommissionAsync(
                            commission.BaseAmount,
                            commission.Rate
                        );
                    }

                    await _commissionService.AddCommissionAsync(commission);
                    TempData["Success"] = "Commission added successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = commission.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await _employeeService.GetByIdAsync(commission.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.EmployeeRate = employee?.CommissionRate ?? 0;

            return View(commission);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var commissions = await _commissionService.GetEmployeeCommissionsAsync(0);
            var commission = commissions.FirstOrDefault(c => c.Id == id);

            if (commission == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(commission.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(commission);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Commission commission)
        {
            if (id != commission.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Recalculate amount if base amount or rate changed
                    if (commission.BaseAmount > 0 && commission.Rate > 0)
                    {
                        commission.Amount = await _commissionService.CalculateCommissionAsync(
                            commission.BaseAmount,
                            commission.Rate
                        );
                    }

                    await _commissionService.UpdateCommissionAsync(commission);
                    TempData["Success"] = "Commission updated successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = commission.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await _employeeService.GetByIdAsync(commission.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(commission);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var commissions = await _commissionService.GetEmployeeCommissionsAsync(0);
            var commission = commissions.FirstOrDefault(c => c.Id == id);

            if (commission == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(commission.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(commission);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var commissions = await _commissionService.GetEmployeeCommissionsAsync(0);
            var commission = commissions.FirstOrDefault(c => c.Id == id);

            if (commission != null)
            {
                var employeeId = commission.EmployeeId;
                await _commissionService.DeleteCommissionAsync(id);
                TempData["Success"] = "Commission deleted successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }

            return NotFound();
        }

        // ========================
        // Payment Operations
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(int commissionId, int employeeId, string? paymentReference = null)
        {
            try
            {
                await _commissionService.MarkCommissionAsPaidAsync(commissionId, paymentReference);
                TempData["Success"] = "Commission marked as paid";
                return RedirectToAction(nameof(Index), new { employeeId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkPayCommissions(int[] commissionIds, int employeeId, string? paymentReference = null)
        {
            if (commissionIds != null && commissionIds.Any())
            {
                await _commissionService.MarkMultipleCommissionsAsPaidAsync(commissionIds, paymentReference);
                TempData["Success"] = $"{commissionIds.Length} commissions marked as paid";
            }
            return RedirectToAction(nameof(Index), new { employeeId });
        }

        // ========================
        // Reports & Export
        // ========================

        public async Task<IActionResult> Report(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var commissions = await _commissionService.GetEmployeeCommissionsAsync(employeeId, null, fromDate, toDate);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employeeId;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.TotalAmount = commissions.Sum(c => c.Amount);
            ViewBag.PaidAmount = commissions.Where(c => c.IsPaid).Sum(c => c.Amount);
            ViewBag.PendingAmount = commissions.Where(c => !c.IsPaid).Sum(c => c.Amount);

            return View(commissions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var report = await _commissionService.ExportCommissionReportAsync(employeeId, fromDate, toDate);
            return File(report, "text/csv", $"Commissions_{employeeId}_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> TopEarners(int count = 10)
        {
            var topEarners = await _commissionService.GetTopCommissionEarnersAsync(count);
            return View(topEarners);
        }

        public async Task<IActionResult> MonthlyReport(int employeeId, int year)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var monthlyData = await _commissionService.GetMonthlyCommissionReportAsync(employeeId, year);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employeeId;
            ViewBag.Year = year;
            ViewBag.TotalYearly = monthlyData.Sum(x => x.Value);

            return View(monthlyData);
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetEmployeeCommissionSummary(int employeeId)
        {
            var total = await _commissionService.GetEmployeeTotalCommissionAsync(employeeId);
            var pending = await _commissionService.GetEmployeePendingCommissionAsync(employeeId);
            var paid = total - pending;

            return Json(new
            {
                total = total,
                pending = pending,
                paid = paid,
                commissionRate = (await _employeeService.GetByIdAsync(employeeId))?.CommissionRate ?? 0
            });
        }

        [HttpPost]
        public async Task<IActionResult> CalculateCommission(decimal amount, decimal rate)
        {
            var commission = await _commissionService.CalculateCommissionAsync(amount, rate);
            return Json(new { commission = commission });
        }
    }

    // Helper class for employee summary
    public class EmployeeCommissionSummary
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal TotalCommission { get; set; }
    }
}