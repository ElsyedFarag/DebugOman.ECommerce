using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Employees;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class EmployeesController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly ILogger<EmployeesController> _logger;

        public EmployeesController(
            IEmployeeService employeeService,
            ILogger<EmployeesController> logger)
        {
            _employeeService = employeeService;
            _logger = logger;
        }

        // Helper methods
        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

        // ========================
        // Index / List
        // ========================
        public async Task<IActionResult> Index(string search = "", string status = "all", int page = 1)
        {
            try
            {
                var employees = await _employeeService.GetAllAsync();
                var employeeList = employees.ToList();

                // Apply search filter
                if (!string.IsNullOrWhiteSpace(search))
                {
                    employeeList = employeeList.Where(e =>
                        (e.FirstName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (e.LastName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (e.Email?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (e.PhoneNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (e.EmployeeCode?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
                }

                // Apply status filter
                if (status == "active")
                {
                    employeeList = employeeList.Where(e => e.IsActive).ToList();
                }

                // Pagination
                int pageSize = 10;
                var totalCount = employeeList.Count;
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
                var pagedEmployees = employeeList.Skip((page - 1) * pageSize).Take(pageSize).ToList();

                // Map to ViewModel
                var viewModel = new EmployeeIndexViewModel
                {
                    TotalEmployees = await _employeeService.GetTotalEmployeesCountAsync(),
                    ActiveCount = await _employeeService.GetActiveEmployeesCountAsync(),
                    VerifiedCount = await _employeeService.GetVerifiedEmployeesCountAsync(),
                    SearchTerm = search,
                    StatusFilter = status,
                    CurrentPage = page,
                    TotalPages = totalPages,
                    TotalCount = totalCount,
                    PageSize = pageSize,
                    Employees = pagedEmployees.Select(e => new EmployeeListItemViewModel
                    {
                        Id = e.Id,
                        EmployeeCode = e.EmployeeCode,
                        FirstName = e.FirstName,
                        LastName = e.LastName,
                        Email = e.Email,
                        PhoneNumber = e.PhoneNumber,
                        Department = e.Department,
                        Position = e.Position,
                        BaseSalary = e.BaseSalary,
                        IsActive = e.IsActive,
                        IsVerified = e.IsVerified
                    }).ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employees index");
                TempData["Error"] = "An error occurred while loading employees list.";
                return View(new EmployeeIndexViewModel());
            }
        }

        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee == null || employee.Id == 0)
                {
                    TempData["Error"] = $"Employee with ID {id} not found.";
                    return NotFound();
                }


                return View(employee);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing employee details for ID {EmployeeId}", id);
                TempData["Error"] = "An error occurred while loading employee details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // ========================
        // Create
        // ========================
        public IActionResult Create()
        {
            var model = new CreateEmployeeViewModel
            {
                IsActive = true,
                HireDate = DateTime.Now.Date,
                CommissionRate = 0
            };

            ViewBag.Departments = new SelectList(new[] { "IT", "HR", "Sales", "Marketing", "Finance", "Operations", "Customer Service" });
            ViewBag.Positions = new SelectList(new[] { "Manager", "Supervisor", "Senior Staff", "Junior Staff", "Intern", "Consultant" });
            ViewBag.Genders = new SelectList(new[] { "Male", "Female", "Other" });

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateEmployeeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                return View(model);
            }

            try
            {
                var newEmployee = await _employeeService.CreateEmployeeAsync(model);

                // Get the created employee for audit log
                var createdEmployee = await _employeeService.GetByIdAsync(newEmployee.Id);


                TempData["Success"] = $"Employee '{newEmployee.FullName}' created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating employee");
                TempData["Error"] = $"Failed to create employee: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
            }

            ViewBag.Departments = new SelectList(new[] { "IT", "HR", "Sales", "Marketing", "Finance", "Operations", "Customer Service" }, model.Department);
            ViewBag.Positions = new SelectList(new[] { "Manager", "Supervisor", "Senior Staff", "Junior Staff", "Intern", "Consultant" }, model.Position);
            ViewBag.Genders = new SelectList(new[] { "Male", "Female", "Other" }, model.Gender);
            return View(model);
        }

        // ========================
        // Edit
        // ========================
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee == null || employee.Id == 0)
                {
                    TempData["Error"] = $"Employee with ID {id} not found.";
                    return NotFound();
                }

                var viewModel = new EditEmployeeViewModel
                {
                    Id = employee.Id,
                    FirstName = employee.FirstName,
                    LastName = employee.LastName,
                    EmployeeCode = employee.EmployeeCode,
                    IdentityUserId = employee.IdentityUserId,
                    Department = employee.Department,
                    Position = employee.Position,
                    Email = employee.Email,
                    PhoneNumber = employee.PhoneNumber,
                    DateOfBirth = employee.DateOfBirth,
                    Gender = employee.Gender,
                    Address = employee.Address,
                    City = employee.City,
                    State = employee.State,
                    ZipCode = employee.ZipCode,
                    Country = employee.Country,
                    BaseSalary = employee.BaseSalary,
                    CommissionRate = employee.CommissionRate,
                    HireDate = employee.HireDate,
                    HourlyRate = employee.HourlyRate,
                    IsActive = employee.IsActive,
                    IsVerified = employee.IsVerified,
                    BankName = employee.BankName,
                    BankAccountNumber = employee.BankAccountNumber,
                    TaxNumber = employee.TaxNumber,
                    CreatedAt = employee.CreatedAt,
                    LastLoginAt = employee.LastLoginAt,
                    UpdatedAt = employee.UpdatedAt
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for employee ID {EmployeeId}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditEmployeeViewModel model)
        {
            if (id != model.Id)
            {
                TempData["Error"] = "ID mismatch occurred.";
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                return View(model);
            }

            try
            {
                var oldEmployee = await _employeeService.GetByIdAsync(id);
                if (oldEmployee == null)
                {
                    TempData["Error"] = $"Employee with ID {id} not found.";
                    return NotFound();
                }

                await _employeeService.UpdateAsync(model);

                var newEmployee = await _employeeService.GetByIdAsync(id);

                TempData["Success"] = $"Employee '{model.FullName}' updated successfully!";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating employee {EmployeeId}", id);
                TempData["Error"] = $"Failed to update employee: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // ========================
        // Delete
        // ========================
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee == null || employee.Id == 0)
                {
                    TempData["Error"] = $"Employee with ID {id} not found.";
                    return NotFound();
                }

                return View(employee);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for employee ID {EmployeeId}", id);
                TempData["Error"] = "An error occurred while loading delete confirmation.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee == null || employee.Id == 0)
                {
                    TempData["Error"] = $"Employee with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }


                await _employeeService.DeleteAsync(id);
                TempData["Success"] = $"Employee '{employee.FullName}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting employee {EmployeeId}", id);
                TempData["Error"] = $"Failed to delete employee: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Salary Management
        // ========================
        [HttpPost]
        public async Task<IActionResult> UpdateSalary(int id, decimal baseSalary)
        {
            try
            {
                var oldEmployee = await _employeeService.GetByIdAsync(id);
                if (oldEmployee == null)
                {
                    return Json(new { success = false, error = "Employee not found" });
                }

                await _employeeService.UpdateSalaryAsync(id, baseSalary);

                var newEmployee = await _employeeService.GetByIdAsync(id);
               

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating salary for employee {EmployeeId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCommissionRate(int id, decimal commissionRate)
        {
            try
            {
                var oldEmployee = await _employeeService.GetByIdAsync(id);
                if (oldEmployee == null)
                {
                    return Json(new { success = false, error = "Employee not found" });
                }

                await _employeeService.UpdateCommissionRateAsync(id, commissionRate);

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating commission rate for employee {EmployeeId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Bulk Operations
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(string employeeIds)
        {
            if (!string.IsNullOrEmpty(employeeIds))
            {
                try
                {
                    var ids = employeeIds.Split(',').Select(int.Parse);

                    var employeesToDelete = new List<EmployeeDetailsViewModel>();
                    foreach (var id in ids)
                    {
                        var emp = await _employeeService.GetByIdAsync(id);
                        if (emp != null)
                            employeesToDelete.Add(emp);
                    }

                    await _employeeService.BulkDeleteAsync(ids);

                    TempData["Success"] = $"{ids.Count()} employees deleted successfully!";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in bulk delete");
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(string employeeIds, bool isActive)
        {
            if (!string.IsNullOrEmpty(employeeIds))
            {
                try
                {
                    var ids = employeeIds.Split(',').Select(int.Parse);
                    await _employeeService.BulkUpdateStatusAsync(ids, isActive);

                    TempData["Success"] = $"{ids.Count()} employees updated successfully!";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in bulk status update");
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkVerify(string employeeIds, bool isVerified)
        {
            if (!string.IsNullOrEmpty(employeeIds))
            {
                try
                {
                    var ids = employeeIds.Split(',').Select(int.Parse);
                    await _employeeService.BulkUpdateVerificationAsync(ids, isVerified);
                    TempData["Success"] = $"{ids.Count()} employees verified status updated!";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in bulk verification");
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Toggle Operations
        // ========================
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (id <= 0)
                return Json(new { success = false, message = "Invalid employee id" });

            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee == null)
                    return Json(new { success = false, message = "Employee not found" });

                var oldStatus = employee.IsActive;
                await _employeeService.BulkUpdateStatusAsync(new[] { id }, !oldStatus);
                return Json(new { success = true, isActive = !oldStatus });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling employee status {EmployeeId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ToggleVerification(int id)
        {
            if (id <= 0)
                return Json(new { success = false, message = "Invalid employee id" });

            try
            {
                var employee = await _employeeService.GetByIdAsync(id);
                if (employee == null)
                    return Json(new { success = false, message = "Employee not found" });

                var oldStatus = employee.IsVerified;
                await _employeeService.BulkUpdateVerificationAsync(new[] { id }, !oldStatus);
                return Json(new { success = true, isVerified = !oldStatus });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling employee verification {EmployeeId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ========================
        // Export
        // ========================
        [HttpPost]
        public async Task<IActionResult> Export(string format = "CSV")
        {
            try
            {
                var excelData = await _employeeService.ExportEmployeesToExcelAsync();
                TempData["Success"] = "Employees exported successfully!";
                return File(excelData, "text/csv", $"Employees_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting employees");
                TempData["Error"] = $"Failed to export employees: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // ========================
        // Reports / Statistics
        // ========================
        public async Task<IActionResult> Statistics()
        {
            try
            {
                var totalEmployees = await _employeeService.GetTotalEmployeesCountAsync();
                var activeCount = await _employeeService.GetActiveEmployeesCountAsync();
                var verifiedCount = await _employeeService.GetVerifiedEmployeesCountAsync();
                var topEarners = await _employeeService.GetTopEarnersAsync(10);
                var employeesByMonth = await _employeeService.GetEmployeesByJoinMonthAsync(DateTime.Now.Year);

                var viewModel = new EmployeeStatisticsViewModel
                {
                    TotalEmployees = totalEmployees,
                    ActiveEmployees = activeCount,
                    VerifiedEmployees = verifiedCount,
                    TopEarners = topEarners,
                    EmployeesByJoinMonth = employeesByMonth
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employee statistics");
                TempData["Error"] = "An error occurred while loading statistics.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}