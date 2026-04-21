using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;

namespace DebugOman.Infrastructure.Configurations
{
    public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
    {
        public void Configure(EntityTypeBuilder<Employee> builder)
        {
            builder.ToTable("Employees");

            // =====================
            // KEY
            // =====================
            builder.HasKey(e => e.Id);

            // =====================
            // IDENTITY RELATIONSHIP
            // =====================
            builder.Property(e => e.IdentityUserId)
                .HasMaxLength(450);

            builder.HasOne(e => e.IdentityUser)
                .WithOne()
                .HasForeignKey<Employee>(e => e.IdentityUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(e => e.IdentityUserId)
                .IsUnique()
                .HasFilter("[IdentityUserId] IS NOT NULL");

            // =====================
            // NAME
            // =====================
            builder.Property(e => e.FirstName)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(e => e.LastName)
                .IsRequired()
                .HasMaxLength(50);

            // =====================
            // CONTACT INFO
            // =====================
            builder.Property(e => e.Email).HasMaxLength(200);

            builder.HasIndex(e => e.Email)
                .IsUnique()
                .HasFilter("[Email] IS NOT NULL");

            builder.Property(e => e.PhoneNumber).HasMaxLength(50);

            builder.HasIndex(e => e.PhoneNumber)
                .HasFilter("[PhoneNumber] IS NOT NULL");

            // =====================
            // ADDRESS
            // =====================
            builder.Property(e => e.Address).HasMaxLength(300);
            builder.Property(e => e.City).HasMaxLength(100);
            builder.Property(e => e.State).HasMaxLength(100);
            builder.Property(e => e.ZipCode).HasMaxLength(20);
            builder.Property(e => e.Country).HasMaxLength(100);

            builder.Property(e => e.Gender).HasMaxLength(20);

            // =====================
            // STATUS
            // =====================
            builder.Property(e => e.IsActive).HasDefaultValue(true);
            builder.Property(e => e.IsVerified).HasDefaultValue(false);

            // =====================
            // DATES
            // =====================
            builder.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(e => e.LastLoginAt);
            builder.Property(e => e.UpdatedAt);
            builder.Property(e => e.DateOfBirth);

            // =====================
            // WORK INFO
            // =====================
            builder.Property(e => e.BaseSalary)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(e => e.CommissionRate)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);
        }
    }
    public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
    {
        public void Configure(EntityTypeBuilder<Attendance> builder)
        {
            builder.ToTable("Attendances");

            // =====================
            // KEY
            // =====================
            builder.HasKey(a => a.Id);

            // =====================
            // PROPERTIES
            // =====================
            builder.Property(a => a.Date)
                .IsRequired();

            builder.Property(a => a.CheckInTime)
                .HasColumnType("time");

            builder.Property(a => a.CheckOutTime)
                .HasColumnType("time");

            builder.Property(a => a.TotalHours)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            builder.Property(a => a.OvertimeHours)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            builder.Property(a => a.LateMinutes)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            builder.Property(a => a.EarlyLeaveMinutes)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            builder.Property(a => a.Status)
                .HasConversion<int>()
                .HasDefaultValue(AttendanceStatus.Absent);

            builder.Property(a => a.Notes)
                .HasMaxLength(500);

            builder.Property(a => a.ApprovedBy)
                .HasMaxLength(200);

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(a => a.EmployeeId);
            builder.HasIndex(a => a.Date);
            builder.HasIndex(a => new { a.EmployeeId, a.Date })
                .IsUnique();
            builder.HasIndex(a => a.Status);
            builder.HasIndex(a => a.IsApproved);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(a => a.Employee)
                .WithMany(e => e.Attendances)
                .HasForeignKey(a => a.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================
            // DEFAULT VALUES
            // =====================
            builder.Property(a => a.IsApproved)
                .HasDefaultValue(false);

            builder.Property(a => a.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
    public class CommissionConfiguration : IEntityTypeConfiguration<Commission>
    {
        public void Configure(EntityTypeBuilder<Commission> builder)
        {
            builder.ToTable("Commissions");

            // =====================
            // KEY
            // =====================
            builder.HasKey(c => c.Id);

            // =====================
            // PROPERTIES
            // =====================
            builder.Property(c => c.Type)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(c => c.Title)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(c => c.BaseAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(c => c.Rate)
                .HasColumnType("decimal(5,2)")
                .IsRequired();

            builder.Property(c => c.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(c => c.Description)
                .HasMaxLength(500);

            builder.Property(c => c.PaymentReference)
                .HasMaxLength(100);

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(c => c.EmployeeId);
            builder.HasIndex(c => c.OrderId);
            builder.HasIndex(c => c.Type);
            builder.HasIndex(c => c.IsPaid);
            builder.HasIndex(c => c.CommissionDate);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(c => c.Employee)
                .WithMany(e => e.Commissions)
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Order)
                .WithMany()
                .HasForeignKey(c => c.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================
            // DEFAULT VALUES
            // =====================
            builder.Property(c => c.IsPaid)
                .HasDefaultValue(false);

            builder.Property(c => c.CommissionDate)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(c => c.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
    public class BonusConfiguration : IEntityTypeConfiguration<Bonus>
    {
        public void Configure(EntityTypeBuilder<Bonus> builder)
        {
            builder.ToTable("Bonuses");

            // =====================
            // KEY
            // =====================
            builder.HasKey(b => b.Id);

            // =====================
            // PROPERTIES
            // =====================
            builder.Property(b => b.Type)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(b => b.Title)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(b => b.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(b => b.Reason)
                .HasMaxLength(500);

            builder.Property(b => b.ApprovedBy)
                .HasMaxLength(200);

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(b => b.EmployeeId);
            builder.HasIndex(b => b.Type);
            builder.HasIndex(b => b.IsPaid);
            builder.HasIndex(b => b.BonusDate);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(b => b.Employee)
                .WithMany(e => e.Bonuses)
                .HasForeignKey(b => b.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================
            // DEFAULT VALUES
            // =====================
            builder.Property(b => b.IsPaid)
                .HasDefaultValue(false);

            builder.Property(b => b.BonusDate)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(b => b.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }

    public class DeductionConfiguration : IEntityTypeConfiguration<Deduction>
    {
        public void Configure(EntityTypeBuilder<Deduction> builder)
        {
            builder.ToTable("Deductions");

            // =====================
            // KEY
            // =====================
            builder.HasKey(d => d.Id);

            // =====================
            // PROPERTIES
            // =====================
            builder.Property(d => d.Type)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(d => d.Title)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(d => d.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(d => d.Reason)
                .HasMaxLength(500);

            builder.Property(d => d.ApprovedBy)
                .HasMaxLength(200);

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(d => d.EmployeeId);
            builder.HasIndex(d => d.Type);
            builder.HasIndex(d => d.IsDeducted);
            builder.HasIndex(d => d.DeductionDate);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(d => d.Employee)
                .WithMany(e => e.Deductions)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================
            // DEFAULT VALUES
            // =====================
            builder.Property(d => d.IsDeducted)
                .HasDefaultValue(false);

            builder.Property(d => d.DeductionDate)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(d => d.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }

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