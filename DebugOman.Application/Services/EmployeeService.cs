using System.Text;
using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Employees;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public EmployeeService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // ========================
        // Basic CRUD Operations
        // ========================

        public async Task<EmployeeDetailsViewModel> GetByIdAsync(int id)
        {
            var employee = await _unitOfWork.Repository<Employee>().FirstOrDefaultAsync(
                predicate: e => e.Id == id,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: true);

            if (employee == null)
                return null;

            return MapToDetailsViewModel(employee);
        }

        public async Task<IEnumerable<Employee>> GetAllAsync()
        {
            var employees = await _unitOfWork.Repository<Employee>().GetAllAsync(
                predicate: e => true,
                include: q => q.Include(e => e.IdentityUser),
                orderBy: q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
                asNoTracking: true);

            return employees;
        }

        public async Task<IEnumerable<Employee>> GetActiveEmployeesAsync()
        {
            return await _unitOfWork.Repository<Employee>().GetAllAsync(
                predicate: e => e.IsActive,
                include: q => q.Include(e => e.IdentityUser),
                orderBy: q => q.OrderBy(e => e.FirstName),
                asNoTracking: true);
        }

        public async Task<CreateEmployeeViewModel> CreateEmployeeAsync(CreateEmployeeViewModel employee)
        {
            // 1. Generate Employee Code
            var employeeCode = await GenerateEmployeeCodeAsync();

            // 2. Validate Employee Code
            if (!await IsEmployeeCodeUniqueAsync(employeeCode))
                throw new ApplicationException($"Code '{employeeCode}' already exists");

            // 3. Validate Email
            if (!string.IsNullOrWhiteSpace(employee.Email) && !await IsEmailUniqueAsync(employee.Email))
                throw new ApplicationException($"Email '{employee.Email}' already exists");

            // 4. Validate Phone
            if (!string.IsNullOrWhiteSpace(employee.PhoneNumber) && !await IsPhoneUniqueAsync(employee.PhoneNumber))
                throw new ApplicationException($"Phone '{employee.PhoneNumber}' already exists");

            // 5. Calculate Hourly Rate
            if ((employee.HourlyRate ?? 0) <= 0 && (employee.BaseSalary ?? 0) > 0)
                employee.HourlyRate = employee.BaseSalary.Value / 160;

            using var transaction = await _unitOfWork.BeginTransactionAsync();

            try
            {
                // 6. Create Identity User
                var user = new ApplicationUser
                {
                    UserName = employee.Email,
                    Email = employee.Email,
                    EmailConfirmed = true
                };

                var password = string.IsNullOrWhiteSpace(employee.Password) ? "P@$$w0rd" : employee.Password;
                var result = await _userManager.CreateAsync(user, password);

                if (!result.Succeeded)
                    throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));

                // 7. Assign Role
                await _userManager.AddToRoleAsync(user, RoleConst.Employee);

                // 8. Create Employee Entity
                var model = new Employee
                {
                    FirstName = employee.FirstName,
                    LastName = employee.LastName,
                    EmployeeCode = employeeCode,
                    Email = employee.Email,
                    PhoneNumber = employee.PhoneNumber,
                    Department = employee.Department,
                    Position = employee.Position,
                    Address = employee.Address,
                    City = employee.City,
                    State = employee.State,
                    ZipCode = employee.ZipCode,
                    Country = employee.Country,
                    Gender = employee.Gender,
                    DateOfBirth = employee.DateOfBirth,
                    HireDate = employee.HireDate,
                    BaseSalary = employee.BaseSalary ?? 0,
                    CommissionRate = employee.CommissionRate ?? 0,
                    HourlyRate = employee.HourlyRate ?? 0,
                    BankName = employee.BankName,
                    BankAccountNumber = employee.BankAccountNumber,
                    TaxNumber = employee.TaxNumber,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsVerified = true,
                    IdentityUserId = user.Id
                };

                await _unitOfWork.Repository<Employee>().AddAsync(model);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                employee.Id = model.Id;
                employee.EmployeeCode = model.EmployeeCode;
                return employee;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task UpdateAsync(EditEmployeeViewModel employee)
        {
            var existing = await _unitOfWork.Repository<Employee>().FirstOrDefaultAsync(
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
                employee.HourlyRate = employee.BaseSalary / 160;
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
            existing.BaseSalary = employee.BaseSalary ?? 0;
            existing.BankName = employee.BankName;
            existing.BankAccountNumber = employee.BankAccountNumber;
            existing.Department = employee.Department;
            existing.HireDate = employee.HireDate;
            existing.HourlyRate = employee.HourlyRate ?? 0;
            existing.Position = employee.Position;
            existing.TaxNumber = employee.TaxNumber;
            existing.CommissionRate = employee.CommissionRate ?? 0;
            existing.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Employee>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<EmployeeDetailsViewModel> DeleteAsync(int id)
        {
            var employee = await _unitOfWork.Repository<Employee>().FirstOrDefaultAsync(
                e => e.Id == id,
                include: q => q.Include(e => e.IdentityUser),
                asNoTracking: false);

            if (employee == null)
                throw new Exception("Employee not found");

            var vm = MapToDetailsViewModel(employee);

            // Delete Identity User if exists
            if (!string.IsNullOrEmpty(employee.IdentityUserId))
            {
                var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                if (identityUser != null)
                {
                    var result = await _userManager.DeleteAsync(identityUser);
                    if (!result.Succeeded)
                        throw new Exception("Failed to delete identity user");
                }
            }

            _unitOfWork.Repository<Employee>().Delete(employee);
            await _unitOfWork.SaveChangesAsync();

            return vm;
        }

        public async Task SoftDeleteAsync(int id)
        {
            var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id);
            if (employee == null)
                throw new Exception("Employee not found");

            employee.IsActive = false;
            employee.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(employee.IdentityUserId))
            {
                var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                if (identityUser != null)
                {
                    await _userManager.SetLockoutEnabledAsync(identityUser, true);
                    await _userManager.SetLockoutEndDateAsync(identityUser, DateTimeOffset.MaxValue);
                }
            }

            _unitOfWork.Repository<Employee>().Update(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Salary Management
        // ========================

        public async Task UpdateSalaryAsync(int id, decimal baseSalary)
        {
            var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id);
            if (employee == null)
                throw new Exception("Employee not found");

            employee.BaseSalary = baseSalary;
            employee.HourlyRate = baseSalary / 160;
            employee.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Employee>().Update(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task UpdateCommissionRateAsync(int id, decimal commissionRate)
        {
            var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id);
            if (employee == null)
                throw new Exception("Employee not found");

            employee.CommissionRate = commissionRate;
            employee.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Employee>().Update(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Statistics
        // ========================

        public async Task<int> GetTotalEmployeesCountAsync()
        {
            return await _unitOfWork.Repository<Employee>().CountAsync(e => true);
        }

        public async Task<int> GetActiveEmployeesCountAsync()
        {
            return await _unitOfWork.Repository<Employee>().CountAsync(e => e.IsActive);
        }

        public async Task<int> GetVerifiedEmployeesCountAsync()
        {
            return await _unitOfWork.Repository<Employee>().CountAsync(e => e.IsVerified);
        }

        public async Task<Dictionary<string, int>> GetEmployeesByJoinMonthAsync(int year)
        {
            var employees = await _unitOfWork.Repository<Employee>().GetAllAsync(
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
            var employees = await _unitOfWork.Repository<Employee>().GetAllAsync(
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
                return !await _unitOfWork.Repository<Employee>().ExistsAsync(e => e.Email == email && e.Id != excludeId.Value);
            }
            return !await _unitOfWork.Repository<Employee>().ExistsAsync(e => e.Email == email);
        }

        public async Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return true;

            if (excludeId.HasValue)
            {
                return !await _unitOfWork.Repository<Employee>().ExistsAsync(e => e.PhoneNumber == phone && e.Id != excludeId.Value);
            }
            return !await _unitOfWork.Repository<Employee>().ExistsAsync(e => e.PhoneNumber == phone);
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
                return !await _unitOfWork.Repository<Employee>().ExistsAsync(e => e.EmployeeCode == employeeCode && e.Id != excludeId.Value);
            }
            return !await _unitOfWork.Repository<Employee>().ExistsAsync(e => e.EmployeeCode == employeeCode);
        }

        // ========================
        // Bulk Operations
        // ========================

        public async Task BulkUpdateStatusAsync(IEnumerable<int> employeeIds, bool isActive)
        {
            foreach (var id in employeeIds)
            {
                var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id);
                if (employee != null)
                {
                    employee.IsActive = isActive;
                    employee.UpdatedAt = DateTime.UtcNow;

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

                    _unitOfWork.Repository<Employee>().Update(employee);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkUpdateVerificationAsync(IEnumerable<int> employeeIds, bool isVerified)
        {
            foreach (var id in employeeIds)
            {
                var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id);
                if (employee != null)
                {
                    employee.IsVerified = isVerified;
                    employee.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Employee>().Update(employee);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkDeleteAsync(IEnumerable<int> employeeIds)
        {
            foreach (var id in employeeIds)
            {
                var employee = await _unitOfWork.Repository<Employee>().FirstOrDefaultAsync(
                    e => e.Id == id,
                    include: q => q.Include(e => e.IdentityUser),
                    asNoTracking: false);

                if (employee != null)
                {
                    if (!string.IsNullOrEmpty(employee.IdentityUserId))
                    {
                        var identityUser = await _userManager.FindByIdAsync(employee.IdentityUserId);
                        if (identityUser != null)
                        {
                            await _userManager.DeleteAsync(identityUser);
                        }
                    }

                    _unitOfWork.Repository<Employee>().Delete(employee);
                }
            }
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

        // ========================
        // Private Helpers
        // ========================

        private async Task<string> GenerateEmployeeCodeAsync()
        {
            var employees = await _unitOfWork.Repository<Employee>().GetAllAsync(
                orderBy: q => q.OrderByDescending(e => e.Id),
                asNoTracking: true);

            var lastEmployee = employees.FirstOrDefault();

            if (lastEmployee == null || string.IsNullOrEmpty(lastEmployee.EmployeeCode))
            {
                return "EMP001";
            }

            var lastNumber = int.Parse(lastEmployee.EmployeeCode.Substring(3));
            var newNumber = lastNumber + 1;

            return $"EMP{newNumber:D3}";
        }

        private EmployeeDetailsViewModel MapToDetailsViewModel(Employee employee)
        {
            return new EmployeeDetailsViewModel
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                IdentityUserId = employee.IdentityUserId,
                EmployeeCode = employee.EmployeeCode,
                IsActive = employee.IsActive,
                IsVerified = employee.IsVerified,
                DateOfBirth = employee.DateOfBirth,
                Gender = employee.Gender,
                Department = employee.Department,
                Position = employee.Position,
                HireDate = employee.HireDate,
                Email = employee.Email ?? employee.IdentityUser?.Email,
                PhoneNumber = employee.PhoneNumber ?? employee.IdentityUser?.PhoneNumber,
                Address = employee.Address,
                City = employee.City,
                State = employee.State,
                ZipCode = employee.ZipCode,
                Country = employee.Country,
                BaseSalary = employee.BaseSalary,
                CommissionRate = employee.CommissionRate,
                HourlyRate = employee.HourlyRate,
                BankName = employee.BankName,
                BankAccountNumber = employee.BankAccountNumber,
                TaxNumber = employee.TaxNumber,
                CreatedAt = employee.CreatedAt,
                UpdatedAt = employee.UpdatedAt,
                LastLoginAt = employee.LastLoginAt
            };
        }
    }
}