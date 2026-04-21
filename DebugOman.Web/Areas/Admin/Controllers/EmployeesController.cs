using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeesController : Controller
    {
        private readonly IEmployeeService _employeeService;

        public EmployeesController(
            IEmployeeService employeeService
            )
        {
            _employeeService = employeeService;
        }

        // ========================
        // Employee Management
        // ========================

        public async Task<IActionResult> Index(string search = "", string status = "all", int page = 1)
        {
            int pageSize = 10;
            IEnumerable<Employee> employees;

            if (!string.IsNullOrWhiteSpace(search))
            {
                employees = await _employeeService.SearchEmployeesAsync(search);
            }
            else if (status == "active")
            {
                employees = await _employeeService.GetActiveEmployeesAsync();
            }
            else
            {
                employees = await _employeeService.GetAllAsync();
            }

            var totalCount = employees.Count();
            var pagedEmployees = employees.Skip((page - 1) * pageSize).Take(pageSize);

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.SearchTerm = search;
            ViewBag.StatusFilter = status;
            ViewBag.TotalCount = totalCount;
            ViewBag.ActiveCount = await _employeeService.GetActiveEmployeesCountAsync();
            ViewBag.TotalEmployees = await _employeeService.GetTotalEmployeesCountAsync();
            ViewBag.VerifiedCount = await _employeeService.GetVerifiedEmployeesCountAsync();

            return View(pagedEmployees);
        }

        public async Task<IActionResult> Details(int id)
        {
            var employee = await _employeeService.GetByIdAsync(id);
            if (employee == null || employee.Id == 0)
                return NotFound();

            return View(employee);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee employee, string password, string confirmPassword)
        {
            ModelState.Remove(nameof(employee.IdentityUser));
            ModelState.Remove(nameof(employee.IdentityUserId));

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("password", "Password is required");
            }
            else if (password != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Passwords do not match");
            }
            else if (password.Length < 6)
            {
                ModelState.AddModelError("password", "Password must be at least 6 characters");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var newEmployee = await _employeeService.CreateEmployeeWithUserAsync(employee, password, "Employee");
                    TempData["Success"] = $"Employee '{newEmployee.FullName}' created successfully with user account!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            return View(employee);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var employee = await _employeeService.GetByIdAsync(id);
            if (employee == null || employee.Id == 0)
                return NotFound();

            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Employee employee)
        {
            if (id != employee.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _employeeService.UpdateAsync(employee);
                    TempData["Success"] = "Employee updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(employee);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var employee = await _employeeService.GetByIdAsync(id);
            if (employee == null || employee.Id == 0)
                return NotFound();

            return View(employee);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _employeeService.SoftDeleteAsync(id);
                TempData["Success"] = "Employee deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Salary & Commission Management
        // ========================

        [HttpPost]
        public async Task<IActionResult> UpdateSalary(int id, decimal salaryBase)
        {
            try
            {
                await _employeeService.UpdateSalaryAsync(id, salaryBase);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCommissionRate(int id, decimal commissionRate)
        {
            try
            {
                await _employeeService.UpdateCommissionRateAsync(id, commissionRate);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Bulk Operations
        // ========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(int[] employeeIds)
        {
            if (employeeIds != null && employeeIds.Any())
            {
                await _employeeService.BulkDeleteAsync(employeeIds);
                TempData["Success"] = $"{employeeIds.Length} employees deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(int[] employeeIds, bool isActive)
        {
            if (employeeIds != null && employeeIds.Any())
            {
                await _employeeService.BulkUpdateStatusAsync(employeeIds, isActive);
                TempData["Success"] = $"{employeeIds.Length} employees updated successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkVerify(int[] employeeIds, bool isVerified)
        {
            if (employeeIds != null && employeeIds.Any())
            {
                await _employeeService.BulkUpdateVerificationAsync(employeeIds, isVerified);
                TempData["Success"] = $"{employeeIds.Length} employees verified status updated!";
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var employee = await _employeeService.GetByIdAsync(id);
            if (employee != null && employee.Id != 0)
            {
                employee.IsActive = !employee.IsActive;
                await _employeeService.UpdateAsync(employee);
                return Json(new { success = true, isActive = employee.IsActive });
            }
            return Json(new { success = false });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleVerification(int id)
        {
            var employee = await _employeeService.GetByIdAsync(id);
            if (employee != null && employee.Id != 0)
            {
                employee.IsVerified = !employee.IsVerified;
                await _employeeService.UpdateAsync(employee);
                return Json(new { success = true, isVerified = employee.IsVerified });
            }
            return Json(new { success = false });
        }

        // ========================
        // Export
        // ========================

        [HttpPost]
        public async Task<IActionResult> Export()
        {
            var excelData = await _employeeService.ExportEmployeesToExcelAsync();
            return File(excelData, "text/csv", $"Employees_{DateTime.Now:yyyyMMdd}.csv");
        }
    }
}