using DebugOman.Application.Helpers.Constants;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Infrastructure.Persistence;

public class DatabaseInitializer
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ILogger<DatabaseInitializer> logger)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Starting database initialization...");

            await ApplyMigrationsAsync();
            await CreateRolesAsync();
            await CreateDefaultUsersAsync();

            _logger.LogInformation("Database initialization completed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while initializing the database.");
            throw;
        }
    }

    private async Task ApplyMigrationsAsync()
    {
        _logger.LogInformation("Applying pending migrations...");
        await _context.Database.MigrateAsync();
    }

    private async Task CreateRolesAsync()
    {
        var roles = new[] { RoleConst.Admin, RoleConst.Manager, RoleConst.Employee, RoleConst.Customer, RoleConst.Supplier };

        foreach (var role in roles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
                _logger.LogInformation("Role created: {Role}", role);
            }
        }
    }

    private async Task CreateDefaultUsersAsync()
    {
        string password = "P@$$w0rd";
        await CreateUserIfNotExists("admin@debugoman.com", RoleConst.Admin, password);
        await CreateUserIfNotExists("manager@debugoman.com", RoleConst.Manager, password);
        await CreateUserIfNotExists("employee@debugoman.com", RoleConst.Employee, password);
        await CreateUserIfNotExists("customer@debugoman.com", RoleConst.Customer, password);
        await CreateUserIfNotExists("supplier@debugoman.com", RoleConst.Supplier, password);
    }

    private async Task CreateUserIfNotExists(string email, string role, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user != null)
        {
            _logger.LogInformation("User already exists: {Email}", email);
            return;
        }

        user = new ApplicationUser
        {
            Name = email.Split('@')[0],
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            PhoneNumberConfirmed = true,
            LockoutEnabled = false,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new Exception($"Failed to create user {email}: {errors}");
        }

        if (!await _userManager.IsInRoleAsync(user, role))
        {
            await _userManager.AddToRoleAsync(user, role);
        }

        if (role == RoleConst.Admin ||
            role == RoleConst.Manager ||
            role == RoleConst.Employee)
        {
            await CreateEmployeeRecordAsync(user, email, role);
        }
        if (role == RoleConst.Customer)
            await CreateCustomerRecordAsync(user, email);

        if (role == RoleConst.Supplier)
            await CreateSupplierRecordAsync(user, email);

        _logger.LogInformation("User created: {Email} | Role: {Role}", email, role);
    }
    private async Task CreateEmployeeRecordAsync(ApplicationUser user, string email, string role)
    {
        var existing = await _context.Employees
            .FirstOrDefaultAsync(e =>
                e.IdentityUserId == user.Id ||
                e.Email == email);

        if (existing != null)
            return;

        var name = ExtractNameFromEmail(email);

        var employee = new Employee
        {
            IdentityUserId = user.Id,

            FirstName = name.FirstName,
            LastName = name.LastName,

            Email = email,
            PhoneNumber = user.PhoneNumber,

            EmployeeCode = GenerateEmployeeCode(role),

            Department = role switch
            {
                RoleConst.Admin => "Administration",
                RoleConst.Manager => "Management",
                _ => "Employees"
            },

            Position = role,

            IsActive = true,
            IsVerified = true,

            CreatedAt = DateTime.UtcNow,
            CreatedBy = "DatabaseInitializer",

            HireDate = DateTime.UtcNow,

            Country = "Oman",
            City = "Muscat",

            Address = "Default Address",

            BaseSalary = role switch
            {
                RoleConst.Admin => 3000,
                RoleConst.Manager => 2000,
                _ => 1000
            },

            CommissionRate = 0,
            HourlyRate = 0
        };

        await _context.Employees.AddAsync(employee);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Employee record created for: {Email} | Role: {Role}",
            email,
            role);
    }
    private async Task CreateCustomerRecordAsync(ApplicationUser user, string email)
    {
        var existing = await _context.Customers.FirstOrDefaultAsync(c => c.IdentityUserId == user.Id || c.Email == email);
        if (existing != null) return;

        var name = ExtractNameFromEmail(email);
        var customer = new Customer
        {
            IdentityUserId = user.Id,
            Email = email,
            FirstName = name.FirstName,
            LastName = name.LastName,
            PhoneNumber = user.PhoneNumber,
            CreatedBy = "Initializer",
            CreatedAt = DateTime.UtcNow,
            JoinDate = DateTime.UtcNow,
            DateOfBirth = new DateTime(1990, 1, 1),
            IsActive = true,
            IsVerified = true,
            Country = "Oman",
            City = "Muscat",
            Notes = "Auto-created from user registration"
        };

        await _context.Customers.AddAsync(customer);
        await _context.SaveChangesAsync();

        user.Customer = customer;
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("Customer record created for: {Email}", email);
    }

    private async Task CreateSupplierRecordAsync(IdentityUser user, string email)
    {
        var existing = await _context.Suppliers.FirstOrDefaultAsync(s => s.Email == email);
        if (existing != null) return;

        var name = ExtractNameFromEmail(email);
        var supplier = new Supplier
        {
            Name = $"{name.FirstName} {name.LastName}",
            Email = email,
            Phone = user.PhoneNumber,
            Rating = 0,
            DelayCount = 0,
            IsActive = true
        };

        await _context.Suppliers.AddAsync(supplier);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Supplier record created for: {Email}", email);
    }

    private string GenerateEmployeeCode(string role)
    {
        var prefix = role switch
        {
            RoleConst.Admin => "ADM",
            RoleConst.Manager => "MNG",
            _ => "EMP"
        };

        var count = _context.Employees.Count() + 1;

        return $"{prefix}-{count:D4}";
    }
    private static (string FirstName, string LastName) ExtractNameFromEmail(string email)
    {
        try
        {
            var username = email.Split('@')[0];
            var namePart = username.Replace('.', ' ').Replace('_', ' ').Replace('-', ' ');
            var parts = namePart.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0) return ("Default", "Customer");
            if (parts.Length == 1) return (Capitalize(parts[0]), "Customer");

            return (Capitalize(parts[0]), string.Join(" ", parts.Skip(1).Select(Capitalize)));
        }
        catch
        {
            return ("Default", "Customer");
        }
    }

    private static string Capitalize(string input) =>
        string.IsNullOrEmpty(input) ? input : char.ToUpper(input[0]) + input.Substring(1).ToLower();
}
