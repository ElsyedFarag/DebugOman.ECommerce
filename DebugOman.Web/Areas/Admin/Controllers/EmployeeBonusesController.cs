using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeeBonusesController : Controller
    {
        private readonly IEmployeeBonusService _bonusService;
        private readonly IEmployeeService _employeeService;

        public EmployeeBonusesController(
            IEmployeeBonusService bonusService,
            IEmployeeService employeeService)
        {
            _bonusService = bonusService;
            _employeeService = employeeService;
        }

        // ========================
        // Bonus Views
        // ========================

        public async Task<IActionResult> Index(int? employeeId, bool? isPaid = null)
        {
            if (!employeeId.HasValue)
            {
                // Show list of employees with bonus summary
                var employees = await _employeeService.GetAllAsync();
                var summary = new List<EmployeeBonusSummary>();

                foreach (var emp in employees)
                {
                    var total = await _bonusService.GetEmployeeTotalBonusesAsync(emp.Id);
                    if (total > 0)
                    {
                        summary.Add(new EmployeeBonusSummary
                        {
                            EmployeeId = emp.Id,
                            EmployeeName = emp.FullName,
                            TotalBonuses = total
                        });
                    }
                }

                return View("EmployeeList", summary);
            }

            var employee = await _employeeService.GetByIdAsync(employeeId.Value);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var bonuses = await _bonusService.GetEmployeeBonusesAsync(employeeId.Value, isPaid);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employee.Id;
            ViewBag.TotalBonuses = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId.Value);
            ViewBag.PendingBonuses = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId.Value, false);
            ViewBag.PaidBonuses = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId.Value, true);
            ViewBag.CurrentFilter = isPaid;

            return View("Index", bonuses);
        }

        public async Task<IActionResult> Details(int id)
        {
            var bonuses = await _bonusService.GetEmployeeBonusesAsync(id);
            var employee = await _employeeService.GetByIdAsync(id);

            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.TotalBonuses = bonuses.Sum(b => b.Amount);
            ViewBag.EmployeeId = id;

            return View(bonuses);
        }

        // ========================
        // Bonus Management
        // ========================

        public async Task<IActionResult> Create(int employeeId)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.BonusTypes = Enum.GetValues(typeof(BonusType));

            return View(new Bonus
            {
                EmployeeId = employeeId,
                BonusDate = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Bonus bonus)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _bonusService.AddBonusAsync(bonus);
                    TempData["Success"] = "Bonus added successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = bonus.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await _employeeService.GetByIdAsync(bonus.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.BonusTypes = Enum.GetValues(typeof(BonusType));

            return View(bonus);
        }

        public async Task<IActionResult> Edit(int id,int empId)
        {
            var bonuses = await _bonusService.GetEmployeeBonusesAsync(empId);
            var bonus = bonuses.FirstOrDefault(b => b.Id == id);

            if (bonus == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(bonus.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.BonusTypes = Enum.GetValues(typeof(BonusType));

            return View(bonus);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Bonus bonus)
        {
            if (id != bonus.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _bonusService.UpdateBonusAsync(bonus);
                    TempData["Success"] = "Bonus updated successfully";
                    return RedirectToAction(nameof(Index), new { employeeId = bonus.EmployeeId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            var employee = await _employeeService.GetByIdAsync(bonus.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;
            ViewBag.BonusTypes = Enum.GetValues(typeof(BonusType));

            return View(bonus);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var bonuses = await _bonusService.GetEmployeeBonusesAsync(0);
            var bonus = bonuses.FirstOrDefault(b => b.Id == id);

            if (bonus == null)
                return NotFound();

            var employee = await _employeeService.GetByIdAsync(bonus.EmployeeId);
            ViewBag.EmployeeName = employee?.FullName;

            return View(bonus);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bonuses = await _bonusService.GetEmployeeBonusesAsync(0);
            var bonus = bonuses.FirstOrDefault(b => b.Id == id);

            if (bonus != null)
            {
                var employeeId = bonus.EmployeeId;
                await _bonusService.DeleteBonusAsync(id);
                TempData["Success"] = "Bonus deleted successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }

            return NotFound();
        }

        // ========================
        // Payment Operations
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(int bonusId, int employeeId)
        {
            try
            {
                await _bonusService.MarkBonusAsPaidAsync(bonusId);
                TempData["Success"] = "Bonus marked as paid";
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
        public async Task<IActionResult> BulkPayBonuses(int[] bonusIds, int employeeId)
        {
            if (bonusIds != null && bonusIds.Any())
            {
                await _bonusService.MarkMultipleBonusesAsPaidAsync(bonusIds);
                TempData["Success"] = $"{bonusIds.Length} bonuses marked as paid";
            }
            return RedirectToAction(nameof(Index), new { employeeId });
        }

        // ========================
        // Quick Add Operations
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPerformanceBonus(int employeeId, decimal amount, string reason)
        {
            try
            {
                await _bonusService.AddPerformanceBonusAsync(employeeId, amount, reason);
                TempData["Success"] = "Performance bonus added successfully";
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
        public async Task<IActionResult> AddYearEndBonus(int employeeId, decimal amount)
        {
            try
            {
                await _bonusService.AddYearEndBonusAsync(employeeId, amount);
                TempData["Success"] = "Year-end bonus added successfully";
                return RedirectToAction(nameof(Index), new { employeeId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { employeeId });
            }
        }

        // ========================
        // Reports & Export
        // ========================

        public async Task<IActionResult> Report(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var employee = await _employeeService.GetByIdAsync(employeeId);
            if (employee == null || employee.Id == 0)
                return NotFound();

            var bonuses = await _bonusService.GetEmployeeBonusesAsync(employeeId, null, fromDate, toDate);

            ViewBag.EmployeeName = employee.FullName;
            ViewBag.EmployeeId = employeeId;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.TotalAmount = bonuses.Sum(b => b.Amount);
            ViewBag.PaidAmount = bonuses.Where(b => b.IsPaid).Sum(b => b.Amount);
            ViewBag.PendingAmount = bonuses.Where(b => !b.IsPaid).Sum(b => b.Amount);

            return View(bonuses);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(int employeeId, DateTime? fromDate, DateTime? toDate)
        {
            var report = await _bonusService.ExportBonusReportAsync(employeeId, fromDate, toDate);
            return File(report, "text/csv", $"Bonuses_{employeeId}_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> TopReceivers(int count = 10)
        {
            var topReceivers = await _bonusService.GetTopBonusReceiversAsync(count);
            return View(topReceivers);
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpGet]
        public async Task<IActionResult> GetEmployeeBonusSummary(int employeeId)
        {
            var total = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId);
            var pending = await _bonusService.GetEmployeeTotalBonusesAsync(employeeId, false);
            var paid = total - pending;

            return Json(new
            {
                total = total,
                pending = pending,
                paid = paid
            });
        }
    }

    // Helper class for employee summary
    public class EmployeeBonusSummary
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal TotalBonuses { get; set; }
    }
}