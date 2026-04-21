using Microsoft.EntityFrameworkCore;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace DebugOman.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSets
    public DbSet<Product> Products { get; set; }
    public DbSet<Brand> Brands { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<ProductImage> ProductImages { get; set; }
    public DbSet<ProductVariant> ProductVariants { get; set; }
    public DbSet<ProductTag> ProductTags { get; set; }
    public DbSet<Inventory> Inventories { get; set; }
    public DbSet<ProductRating> ProductRatings { get; set; }
    public DbSet<ProductPriceHistory> ProductPriceHistories { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<ProductSupplier> ProductSuppliers { get; set; }

    public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
    public DbSet<PurchaseOrderLine> PurchaseOrderLines { get; set; }
    public DbSet<GoodsReceiveNote> GoodsReceiveNotes { get; set; }
    public DbSet<PurchaseReturn> PurchaseReturns { get; set; }

    public DbSet<Customer> Customers { get; set; }
    public DbSet<CustomerAddress> CustomerAddresses { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderLine> OrderLines { get; set; }

    public DbSet<SystemSetting> SystemSettings { get; set; }
    public DbSet<SystemSettingGroup> SystemSettingGroups { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<CommissionTransaction> CommissionTransactions { get; set; }
    public DbSet<Attendance> Attendances { get; set; }
    public DbSet<Commission> Commissions { get; set; }
    public DbSet<Bonus> Bonuses { get; set; }
    public DbSet<Deduction> Deductions { get; set; }
    public DbSet<Salary> Salaries { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all configurations from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Global query filters for soft delete
        modelBuilder.Entity<Product>().HasQueryFilter(p => !p.IsDeleted);

        // Configure decimal precision globally
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                {
                    property.SetPrecision(18);
                    property.SetScale(2);
                }
            }
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is Product &&
                       (e.State == EntityState.Added || e.State == EntityState.Modified));

        foreach (var entry in entries)
        {
            var product = (Product)entry.Entity;

            if (entry.State == EntityState.Added)
            {
                product.CreatedAt = DateTime.UtcNow;
                product.CreatedBy = GetCurrentUser();
            }

            product.UpdatedAt = DateTime.UtcNow;
            product.UpdatedBy = GetCurrentUser();
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    private string GetCurrentUser()
    {
        // Implement based on your authentication (HttpContext, IHttpContextAccessor, etc.)
        return "System";
    }
}