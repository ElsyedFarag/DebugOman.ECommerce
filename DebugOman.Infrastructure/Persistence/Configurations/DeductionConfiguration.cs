using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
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
}