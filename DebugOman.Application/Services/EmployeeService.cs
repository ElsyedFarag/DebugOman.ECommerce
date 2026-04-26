using System.Linq.Expressions;
using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IRepository<Employee> _employeeRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public EmployeeService(
            IRepository<Employee> employeeRepository,
            IUnitOfWork unitOfWork,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _employeeRepository = employeeRepository;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // ========================
        // Basic CRUD Operations
        // ========================

        public async Task<Employee> GetByIdAsync(int id)
        {
            var employee = await _employeeRepository.FirstOrDefaultAsync(
                predicate: e => e.Id == id,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: true);

            return employee ?? new Employee();
        }

        public async Task<IEnumerable<Employee>> GetAllAsync()
        {
            return await _employeeRepository.GetAllAsync(
                predicate: e => true,
                include: q => q.Include(e => e.IdentityUser),
                orderBy: q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
                asNoTracking: true);
        }

        public async Task<Employee> CreateEmployeeWithUserAsync(Employee employee, string password, string role = "Employee")
        {
            // 1. Generate Employee Code if not provided
            if (string.IsNullOrWhiteSpace(employee.EmployeeCode))
            {
                employee.EmployeeCode = await GenerateEmployeeCodeAsync();
            }

            // 2. Validate unique email
            if (!string.IsNullOrWhiteSpace(employee.Email) && !await IsEmailUniqueAsync(employee.Email))
                throw new Exception($"Employee with email '{employee.Email}' already exists");

            // 3. Validate unique phone
            if (!string.IsNullOrWhiteSpace(employee.PhoneNumber) && !await IsPhoneUniqueAsync(employee.PhoneNumber))
                throw new Exception($"Employee with phone '{employee.PhoneNumber}' already exists");

            // 4. Validate unique employee code
            if (!await IsEmployeeCodeUniqueAsync(employee.EmployeeCode))
                throw new Exception($"Employee with code '{employee.EmployeeCode}' already exists");

            // 5. Create Identity User
            var identityUser = new IdentityUser
            {
                UserName = employee.Email,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                EmailConfirmed = true,
                PhoneNumberConfirmed = true
            };

            // 6. Create user in Identity
            var createUserResult = await _userManager.CreateAsync(identityUser, password);

            if (!createUserResult.Succeeded)
            {
                var errors = string.Join(", ", createUserResult.Errors.Select(e => e.Description));
                throw new Exception($"Failed to create user account: {errors}");
            }

            // 7. Assign role to user
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }

            var roleResult = await _userManager.AddToRoleAsync(identityUser, role);
            if (!roleResult.Succeeded)
            {
                // Rollback: Delete the user if role assignment fails
                await _userManager.DeleteAsync(identityUser);
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                throw new Exception($"Failed to assign role: {errors}");
            }

            // 8. Calculate HourlyRate from BaseSalary if not set
            if (employee.HourlyRate == 0 && employee.BaseSalary > 0)
            {
                // Assuming 20 working days per month, 8 hours per day
                employee.HourlyRate = employee.BaseSalary / (20 * 8);
            }

            // 9. Link IdentityUser to Employee
            employee.IdentityUserId = identityUser.Id;
            employee.IdentityUser = identityUser;
            employee.CreatedAt = DateTime.UtcNow;
            employee.IsActive = true;
            employee.IsVerified = true;

            // 10. Save Employee
            await _employeeRepository.AddAsync(employee);
            await _unitOfWork.SaveChangesAsync();

            return employee;
        }

        private async Task<string> GenerateEmployeeCodeAsync()
        {
            var lastEmployee = await _employeeRepository.GetAllAsync(
                orderBy: q => q.OrderByDescending(e => e.Id),
                asNoTracking: true);

            var lastCode = lastEmployee.FirstOrDefault()?.EmployeeCode;

            if (string.IsNullOrEmpty(lastCode))
            {
                return "EMP001";
            }

            var lastNumber = int.Parse(lastCode.Substring(3));
            var newNumber = lastNumber + 1;

            return $"EMP{newNumber:D3}";
        }

        public async Task UpdateAsync(Employee employee)
        {
            var existing = await _employeeRepository.FirstOrDefaultAsync(
                e => e.Id == employee.Id,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: false);

            if (existing == null)
                throw new Exception("Employee not found");

            // Check email uniqueness
            if (!string.IsNullOrWhiteSpace(employee.Email) &&
                existing.Email != employee.Email &&
                !await IsEmailUniqueAsync(employee.Email, employee.Id))
                throw new Exception($"Employee with email '{employee.Email}' already exists");

            // Check phone uniqueness
            if (!string.IsNullOrWhiteSpace(employee.PhoneNumber) &&
                existing.PhoneNumber != employee.PhoneNumber &&
                !await IsPhoneUniqueAsync(employee.PhoneNumber, employee.Id))
                throw new Exception($"Employee with phone '{employee.PhoneNumber}' already exists");

            // Update Identity User if needed
            if (!string.IsNullOrEmpty(existing.IdentityUserId) && existing.Email != employee.Email)
            {
                var identityUser = await _userManager.FindByIdAsync(existing.IdentityUserId);
                if (identityUser != null)
                {
                    identityUser.Email = employee.Email;
                    identityUser.UserName = employee.Email;
                    identityUser.PhoneNumber = employee.PhoneNumber;

                    var updateResult = await _userManager.UpdateAsync(identityUser);
                    if (!updateResult.Succeeded)
                    {
                        var errors = string.Join(", ", updateResult.Errors.Select(e => e.Description));
                        throw new Exception($"Failed to update user account: {errors}");
                    }
                }
            }

            // Recalculate HourlyRate if BaseSalary changed
            if (existing.BaseSalary != employee.BaseSalary && employee.BaseSalary > 0)
            {
                employee.HourlyRate = employee.BaseSalary / (20 * 8);
            }

            // Update Employee
            existing.FirstName = employee.FirstName;
            existing.LastName = employee.LastName;
            existing.Email = employee.Email;
            existing.PhoneNumber = employee.PhoneNumber;
            existing.Address = employee.Address;
            existing.City = employee.City;
            existing.State = employee.State;
            existing.ZipCode = employee.ZipCode;
            existing.Country = employee.Country;
            existing.DateOfBirth = employee.DateOfBirth;
            existing.Gender = employee.Gender;
            existing.IsActive = employee.IsActive;
            existing.IsVerified = employee.IsVerified;
            existing.BaseSalary = employee.BaseSalary;
            existing.BankName = employee.BankName;
            existing.BankAccountNumber = employee.BankAccountNumber;
            existing.Department = employee.Department;
            existing.HireDate = employee.HireDate;
            existing.HourlyRate = employee.HourlyRate;
            existing.Position = employee.Position;
            existing.TaxNumber = employee.TaxNumber;
            existing.CommissionRate = employee.CommissionRate;
            existing.UpdatedAt = DateTime.UtcNow;

            _employeeRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var employee = await _employeeRepository.FirstOrDefaultAsync(
                e => e.Id == id,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: false);

            if (employee == null)
                throw new Exception("Employee not found");

            // Delete Identity User if exists
            if (!string.IsNullOrEmpty(employee.IdentityUserId))
            {
                var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                if (identityUser != null)
                {
                    await _userManager.DeleteAsync(identityUser);
                }
            }

            // Delete Employee
            _employeeRepository.Delete(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var employee = await _employeeRepository.GetByIdAsync(id);
            if (employee == null)
                throw new Exception("Employee not found");

            employee.IsActive = false;
            employee.UpdatedAt = DateTime.UtcNow;

            // Lock the Identity User account
            if (!string.IsNullOrEmpty(employee.IdentityUserId))
            {
                var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                if (identityUser != null)
                {
                    await _userManager.SetLockoutEnabledAsync(identityUser, true);
                    await _userManager.SetLockoutEndDateAsync(identityUser, DateTimeOffset.MaxValue);
                }
            }

            _employeeRepository.Update(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Query Operations
        // ========================

        public async Task<IEnumerable<Employee>> GetActiveEmployeesAsync()
        {
            return await _employeeRepository.GetAllAsync(
                predicate: e => e.IsActive,
                include: q => q.Include(e => e.IdentityUser),
                orderBy: q => q.OrderBy(e => e.FirstName),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllAsync();

            return await _employeeRepository.GetAllAsync(
                predicate: e =>
                    e.FirstName.Contains(searchTerm) ||
                    e.LastName.Contains(searchTerm) ||
                    e.EmployeeCode.Contains(searchTerm) ||
                    (e.Email != null && e.Email.Contains(searchTerm)) ||
                    (e.PhoneNumber != null && e.PhoneNumber.Contains(searchTerm)) ||
                    (e.Address != null && e.Address.Contains(searchTerm)),
                include: q => q.Include(e => e.IdentityUser),
                orderBy: q => q.OrderBy(e => e.FirstName),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByJoinDateAsync(DateTime fromDate, DateTime toDate)
        {
            return await _employeeRepository.GetAllAsync(
                predicate: e => e.CreatedAt >= fromDate && e.CreatedAt <= toDate,
                include: q => q.Include(e => e.IdentityUser),
                orderBy: q => q.OrderByDescending(e => e.CreatedAt),
                asNoTracking: true);
        }

        public async Task<Employee?> GetEmployeeByEmailAsync(string email)
        {
            return await _employeeRepository.FirstOrDefaultAsync(
                predicate: e => e.Email == email,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: true);
        }

        public async Task<Employee?> GetEmployeeByPhoneAsync(string phone)
        {
            return await _employeeRepository.FirstOrDefaultAsync(
                predicate: e => e.PhoneNumber == phone,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: true);
        }

        public async Task<Employee?> GetEmployeeByUserIdAsync(string identityUserId)
        {
            return await _employeeRepository.FirstOrDefaultAsync(
                predicate: e => e.IdentityUserId == identityUserId,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: true);
        }

        public async Task<Employee?> GetEmployeeByCodeAsync(string employeeCode)
        {
            return await _employeeRepository.FirstOrDefaultAsync(
                predicate: e => e.EmployeeCode == employeeCode,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: true);
        }

        // ========================
        // Statistics
        // ========================

        public async Task<int> GetTotalEmployeesCountAsync()
        {
            return await _employeeRepository.CountAsync(e => true);
        }

        public async Task<int> GetActiveEmployeesCountAsync()
        {
            return await _employeeRepository.CountAsync(e => e.IsActive);
        }

        public async Task<int> GetVerifiedEmployeesCountAsync()
        {
            return await _employeeRepository.CountAsync(e => e.IsVerified);
        }

        public async Task<Dictionary<string, int>> GetEmployeesByJoinMonthAsync(int year)
        {
            var employees = await _employeeRepository.GetAllAsync(
                predicate: e => e.CreatedAt.Year == year,
                asNoTracking: true);

            var monthlyCount = new Dictionary<string, int>();
            var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            for (int i = 1; i <= 12; i++)
            {
                monthlyCount[months[i - 1]] = employees.Count(e => e.CreatedAt.Month == i);
            }

            return monthlyCount;
        }

        public async Task<Dictionary<string, decimal>> GetTopEarnersAsync(int count = 10)
        {
            var employees = await _employeeRepository.GetAllAsync(
                predicate: e => e.BaseSalary > 0,
                orderBy: q => q.OrderByDescending(e => e.BaseSalary),
                asNoTracking: true);

            return employees.Take(count).ToDictionary(
                e => e.FullName,
                e => e.BaseSalary);
        }

        // ========================
        // Validation
        // ========================

        public async Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return true;

            if (excludeId.HasValue)
            {
                return !await _employeeRepository.ExistsAsync(e => e.Email == email && e.Id != excludeId.Value);
            }
            return !await _employeeRepository.ExistsAsync(e => e.Email == email);
        }

        public async Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return true;

            if (excludeId.HasValue)
            {
                return !await _employeeRepository.ExistsAsync(e => e.PhoneNumber == phone && e.Id != excludeId.Value);
            }
            return !await _employeeRepository.ExistsAsync(e => e.PhoneNumber == phone);
        }

        public async Task<bool> IsUsernameUniqueAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return true;

            var user = await _userManager.FindByNameAsync(username);
            return user == null;
        }

        public async Task<bool> IsEmployeeCodeUniqueAsync(string employeeCode, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
                return true;

            if (excludeId.HasValue)
            {
                return !await _employeeRepository.ExistsAsync(e => e.EmployeeCode == employeeCode && e.Id != excludeId.Value);
            }
            return !await _employeeRepository.ExistsAsync(e => e.EmployeeCode == employeeCode);
        }

        // ========================
        // Bulk Operations
        // ========================

        public async Task BulkUpdateStatusAsync(IEnumerable<int> employeeIds, bool isActive)
        {
            foreach (var id in employeeIds)
            {
                var employee = await _employeeRepository.GetByIdAsync(id);
                if (employee != null)
                {
                    employee.IsActive = isActive;
                    employee.UpdatedAt = DateTime.UtcNow;

                    // Lock/Unlock user account based on status
                    if (!string.IsNullOrEmpty(employee.IdentityUserId))
                    {
                        var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                        if (identityUser != null)
                        {
                            if (!isActive)
                            {
                                await _userManager.SetLockoutEnabledAsync(identityUser, true);
                                await _userManager.SetLockoutEndDateAsync(identityUser, DateTimeOffset.MaxValue);
                            }
                            else
                            {
                                await _userManager.SetLockoutEndDateAsync(identityUser, null);
                            }
                        }
                    }

                    _employeeRepository.Update(employee);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkUpdateVerificationAsync(IEnumerable<int> employeeIds, bool isVerified)
        {
            foreach (var id in employeeIds)
            {
                var employee = await _employeeRepository.GetByIdAsync(id);
                if (employee != null)
                {
                    employee.IsVerified = isVerified;
                    employee.UpdatedAt = DateTime.UtcNow;
                    _employeeRepository.Update(employee);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkDeleteAsync(IEnumerable<int> employeeIds)
        {
            foreach (var id in employeeIds)
            {
                var employee = await _employeeRepository.FirstOrDefaultAsync(
                    e => e.Id == id,
                    include: q => q.Include(e => e.IdentityUser),
                    asNoTracking: false);

                if (employee != null)
                {
                    // Delete Identity User if exists
                    if (!string.IsNullOrEmpty(employee.IdentityUserId))
                    {
                        var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                        if (identityUser != null)
                        {
                            await _userManager.DeleteAsync(identityUser);
                        }
                    }

                    _employeeRepository.Delete(employee);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Salary Management
        // ========================

        public async Task UpdateSalaryAsync(int employeeId, decimal newSalary)
        {
            var employee = await _employeeRepository.GetByIdAsync(employeeId);
            if (employee == null)
                throw new Exception("Employee not found");

            employee.BaseSalary = newSalary;
            employee.HourlyRate = newSalary / (20 * 8); // Recalculate hourly rate
            employee.UpdatedAt = DateTime.UtcNow;

            _employeeRepository.Update(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task UpdateCommissionRateAsync(int employeeId, decimal commissionRate)
        {
            var employee = await _employeeRepository.GetByIdAsync(employeeId);
            if (employee == null)
                throw new Exception("Employee not found");

            employee.CommissionRate = commissionRate;
            employee.UpdatedAt = DateTime.UtcNow;

            _employeeRepository.Update(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // User Management
        // ========================

        public async Task<bool> ResetUserPasswordAsync(string userId, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            return result.Succeeded;
        }

        public async Task<bool> LockUserAsync(string userId, int days)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddDays(days));

            return true;
        }

        public async Task<bool> UnlockUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            await _userManager.SetLockoutEndDateAsync(user, null);

            return true;
        }

        // ========================
        // Export
        // ========================

        public async Task<byte[]> ExportEmployeesToExcelAsync()
        {
            var employees = await GetAllAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Employee Code,Full Name,Email,Phone,Department,Position,Base Salary,Commission Rate,Hourly Rate,Is Active,Is Verified,Hire Date,Created At");

            foreach (var employee in employees)
            {
                csv.AppendLine($"\"{employee.EmployeeCode}\",\"{employee.FullName}\",\"{employee.Email}\",\"{employee.PhoneNumber}\",\"{employee.Department}\",\"{employee.Position}\",{employee.BaseSalary},{employee.CommissionRate},{employee.HourlyRate},\"{(employee.IsActive ? "Yes" : "No")}\",\"{(employee.IsVerified ? "Yes" : "No")}\",\"{employee.HireDate:yyyy-MM-dd}\",\"{employee.CreatedAt:yyyy-MM-dd HH:mm}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }
    }
}