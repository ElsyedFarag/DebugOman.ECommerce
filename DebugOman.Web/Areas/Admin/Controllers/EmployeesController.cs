using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeesController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly IAuditLogService _auditLogService;

        public EmployeesController(
            IEmployeeService employeeService,
            IAuditLogService auditLogService)
        {
            _employeeService = employeeService;
            _auditLogService = auditLogService;
        }

        // Helper method to get current user info
        private (string userId, string userName) GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
            var userName = User.Identity?.Name ?? "System";
            return (userId, userName);
        }

        // ========================
        // Employee Management
        // ========================

        public async Task<IActionResult> Index(string search = "", string status = "all", int page = 1)
        {
            var (userId, userName) = GetCurrentUser();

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

            // Log view action
            await _auditLogService.LogViewAsync(userId, userName, "Employees", null);

            return View(pagedEmployees);
        }

        public async Task<IActionResult> Details(int id)
        {
            var (userId, userName) = GetCurrentUser();

            var employee = await _employeeService.GetByIdAsync(id);
            if (employee == null || employee.Id == 0)
                return NotFound();

            // Log view details
            await _auditLogService.LogViewAsync(userId, userName, "Employee", id.ToString());

            return View(employee);
        }

        public IActionResult Create()
        {
            ViewBag.Departments = new SelectList(new[] { "IT", "HR", "Sales", "Marketing", "Finance", "Operations", "Customer Service" });
            ViewBag.Positions = new SelectList(new[] { "Manager", "Supervisor", "Senior Staff", "Junior Staff", "Intern", "Consultant" });
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee employee, string password, string confirmPassword)
        {
            var (userId, userName) = GetCurrentUser();

            ModelState.Remove(nameof(employee.IdentityUser));
            ModelState.Remove(nameof(employee.IdentityUserId));
            ModelState.Remove(nameof(employee.EmployeeCode));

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

                    // Log create action
                    await _auditLogService.LogCreateAsync(newEmployee, userId, userName, "Employee", newEmployee.Id.ToString());

                    TempData["Success"] = $"Employee '{newEmployee.FullName}' created successfully with user account!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    // Log error
                    await _auditLogService.LogAsync(userId, userName, "Create", "Employee", null, null, null, null, "Employees", "Create", false, ex.Message);
                    ModelState.AddModelError("", ex.Message);
                }
            }

            ViewBag.Departments = new SelectList(new[] { "IT", "HR", "Sales", "Marketing", "Finance", "Operations", "Customer Service" }, employee.Department);
            ViewBag.Positions = new SelectList(new[] { "Manager", "Supervisor", "Senior Staff", "Junior Staff", "Intern", "Consultant" }, employee.Position);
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
            var (userId, userName) = GetCurrentUser();

            if (id != employee.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Get old values for audit
                    var oldEmployee = await _employeeService.GetByIdAsync(id);

                    await _employeeService.UpdateAsync(employee);

                    // Log update action with old and new values
                    await _auditLogService.LogUpdateAsync(oldEmployee, employee, userId, userName, "Employee", id.ToString());

                    TempData["Success"] = "Employee updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    // Log error
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(), null, null, null, "Employees", "Edit", false, ex.Message);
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
            var (userId, userName) = GetCurrentUser();

            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                await _employeeService.SoftDeleteAsync(id);

                // Log delete action
                await _auditLogService.LogDeleteAsync(employee, userId, userName, "Employee", id.ToString());

                TempData["Success"] = "Employee deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // Log error
                await _auditLogService.LogAsync(userId, userName, "Delete", "Employee", id.ToString(), null, null, null, "Employees", "Delete", false, ex.Message);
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
            var (userId, userName) = GetCurrentUser();

            try
            {
                var oldEmployee = await _employeeService.GetByIdAsync(id);
                var oldSalary = oldEmployee?.BaseSalary ?? 0;

                await _employeeService.UpdateSalaryAsync(id, salaryBase);

                // Log salary update
                await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                    $"Salary updated from {oldSalary:C} to {salaryBase:C}",
                    $"{{\"BaseSalary\": {oldSalary}}}",
                    $"{{\"BaseSalary\": {salaryBase}}}",
                    "Employees", "UpdateSalary", true, null);

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                    "Failed to update salary", null, null, "Employees", "UpdateSalary", false, ex.Message);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCommissionRate(int id, decimal commissionRate)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var oldEmployee = await _employeeService.GetByIdAsync(id);
                var oldRate = oldEmployee?.CommissionRate ?? 0;

                await _employeeService.UpdateCommissionRateAsync(id, commissionRate);

                // Log commission rate update
                await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                    $"Commission rate updated from {oldRate}% to {commissionRate}%",
                    $"{{\"CommissionRate\": {oldRate}}}",
                    $"{{\"CommissionRate\": {commissionRate}}}",
                    "Employees", "UpdateCommissionRate", true, null);

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                    "Failed to update commission rate", null, null, "Employees", "UpdateCommissionRate", false, ex.Message);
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
            var (userId, userName) = GetCurrentUser();

            if (employeeIds != null && employeeIds.Any())
            {
                try
                {
                    await _employeeService.BulkDeleteAsync(employeeIds);

                    // Log bulk delete
                    await _auditLogService.LogAsync(userId, userName, "Delete", "Employees",
                        string.Join(",", employeeIds),
                        $"Bulk deleted {employeeIds.Length} employees",
                        null, null, "Employees", "BulkDelete", true, null);

                    TempData["Success"] = $"{employeeIds.Length} employees deleted successfully!";
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Delete", "Employees",
                        string.Join(",", employeeIds),
                        $"Failed to bulk delete employees",
                        null, null, "Employees", "BulkDelete", false, ex.Message);
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(int[] employeeIds, bool isActive)
        {
            var (userId, userName) = GetCurrentUser();

            if (employeeIds != null && employeeIds.Any())
            {
                try
                {
                    await _employeeService.BulkUpdateStatusAsync(employeeIds, isActive);

                    // Log bulk status update
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employees",
                        string.Join(",", employeeIds),
                        $"Bulk updated status to {(isActive ? "Active" : "Inactive")} for {employeeIds.Length} employees",
                        null, null, "Employees", "BulkUpdateStatus", true, null);

                    TempData["Success"] = $"{employeeIds.Length} employees updated successfully!";
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employees",
                        string.Join(",", employeeIds),
                        $"Failed to bulk update status",
                        null, null, "Employees", "BulkUpdateStatus", false, ex.Message);
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkVerify(int[] employeeIds, bool isVerified)
        {
            var (userId, userName) = GetCurrentUser();

            if (employeeIds != null && employeeIds.Any())
            {
                try
                {
                    await _employeeService.BulkUpdateVerificationAsync(employeeIds, isVerified);

                    // Log bulk verification update
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employees",
                        string.Join(",", employeeIds),
                        $"Bulk updated verification to {(isVerified ? "Verified" : "Unverified")} for {employeeIds.Length} employees",
                        null, null, "Employees", "BulkVerify", true, null);

                    TempData["Success"] = $"{employeeIds.Length} employees verified status updated!";
                }
                catch (Exception ex)
                {
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employees",
                        string.Join(",", employeeIds),
                        $"Failed to bulk update verification",
                        null, null, "Employees", "BulkVerify", false, ex.Message);
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // AJAX Actions
        // ========================

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee != null && employee.Id != 0)
                {
                    var oldStatus = employee.IsActive;
                    employee.IsActive = !employee.IsActive;
                    await _employeeService.UpdateAsync(employee);

                    // Log status toggle
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                        $"Status changed from {(oldStatus ? "Active" : "Inactive")} to {(employee.IsActive ? "Active" : "Inactive")}",
                        $"{{\"IsActive\": {oldStatus.ToString().ToLower()}}}",
                        $"{{\"IsActive\": {employee.IsActive.ToString().ToLower()}}}",
                        "Employees", "ToggleStatus", true, null);

                    return Json(new { success = true, isActive = employee.IsActive });
                }
                return Json(new { success = false });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                    "Failed to toggle status", null, null, "Employees", "ToggleStatus", false, ex.Message);
                return Json(new { success = false });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ToggleVerification(int id)
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee != null && employee.Id != 0)
                {
                    var oldStatus = employee.IsVerified;
                    employee.IsVerified = !employee.IsVerified;
                    await _employeeService.UpdateAsync(employee);

                    // Log verification toggle
                    await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                        $"Verification changed from {(oldStatus ? "Verified" : "Unverified")} to {(employee.IsVerified ? "Verified" : "Unverified")}",
                        $"{{\"IsVerified\": {oldStatus.ToString().ToLower()}}}",
                        $"{{\"IsVerified\": {employee.IsVerified.ToString().ToLower()}}}",
                        "Employees", "ToggleVerification", true, null);

                    return Json(new { success = true, isVerified = employee.IsVerified });
                }
                return Json(new { success = false });
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Update", "Employee", id.ToString(),
                    "Failed to toggle verification", null, null, "Employees", "ToggleVerification", false, ex.Message);
                return Json(new { success = false });
            }
        }

        // ========================
        // Export
        // ========================

        [HttpPost]
        public async Task<IActionResult> Export()
        {
            var (userId, userName) = GetCurrentUser();

            try
            {
                var excelData = await _employeeService.ExportEmployeesToExcelAsync();

                // Log export action
                await _auditLogService.LogExportAsync(userId, userName, "Employees", "CSV");

                return File(excelData, "text/csv", $"Employees_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync(userId, userName, "Export", "Employees", null,
                    "Failed to export employees", null, null, "Employees", "Export", false, ex.Message);
                TempData["Error"] = "Failed to export employees";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}