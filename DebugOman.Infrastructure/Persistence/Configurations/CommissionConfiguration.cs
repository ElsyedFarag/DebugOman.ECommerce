using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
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
}