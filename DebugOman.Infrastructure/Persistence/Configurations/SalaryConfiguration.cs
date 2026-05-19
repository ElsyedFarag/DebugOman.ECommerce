using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class SalaryConfiguration : IEntityTypeConfiguration<Salary>
    {
        public void Configure(EntityTypeBuilder<Salary> builder)
        {
            builder.ToTable("Salaries");

            // =====================
            // KEY
            // =====================
            builder.HasKey(s => s.Id);

            // =====================
            // PROPERTIES
            // =====================
            builder.Property(s => s.MonthName)
                .HasMaxLength(20);

            builder.Property(s => s.BaseSalary)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(s => s.TotalCommissions)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.TotalBonuses)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.OvertimeAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.TotalEarnings)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(s => s.TotalDeductions)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.TaxAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.SocialSecurity)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.HealthInsurance)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.LoanDeduction)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.AbsenceDeduction)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.LateDeduction)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(s => s.NetSalary)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(s => s.Status)
                .HasConversion<int>()
                .HasDefaultValue(SalaryStatus.Pending);

            builder.Property(s => s.PaymentMethod)
                .HasMaxLength(50);

            builder.Property(s => s.PaymentReference)
                .HasMaxLength(100);

            builder.Property(s => s.Notes)
                .HasMaxLength(500);

            builder.Property(s => s.CreatedBy)
                .HasMaxLength(200);

            builder.Property(s => s.ApprovedBy)
                .HasMaxLength(200);

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(s => s.EmployeeId);
            builder.HasIndex(s => new { s.EmployeeId, s.Year, s.Month })
                .IsUnique();
            builder.HasIndex(s => s.Status);
            builder.HasIndex(s => s.PaymentDate);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(s => s.Employee)
                .WithMany(e => e.Salaries)
                .HasForeignKey(s => s.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================
            // DEFAULT VALUES
            // =====================
            builder.Property(s => s.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
}