using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using SixLabors.ImageSharp;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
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
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(u => u.Name)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(al => al.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
}