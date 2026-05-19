using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Persistence.Configurations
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
            builder.Property(e => e.CreatedBy).HasMaxLength(100);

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
}