using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

public class CommissionTransactionConfiguration : IEntityTypeConfiguration<CommissionTransaction>
{
    public void Configure(EntityTypeBuilder<CommissionTransaction> builder)
    {
        builder.ToTable("CommissionTransactions");

        // =====================
        // KEY
        // =====================
        builder.HasKey(ct => ct.Id);

        // =====================
        // PROPERTIES
        // =====================
        builder.Property(ct => ct.OrderAmount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(ct => ct.CommissionRate)
            .HasColumnType("decimal(5,2)")
            .IsRequired();

        builder.Property(ct => ct.CommissionAmount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(ct => ct.CommissionType)
            .HasMaxLength(50)
            .HasDefaultValue("Percentage");

        builder.Property(ct => ct.Notes)
            .HasMaxLength(500);

        builder.Property(ct => ct.PaymentReference)
            .HasMaxLength(100);

        // =====================
        // INDEXES
        // =====================
        builder.HasIndex(ct => ct.EmployeeId);
        builder.HasIndex(ct => ct.OrderId);
        builder.HasIndex(ct => ct.IsPaid);
        builder.HasIndex(ct => ct.CreatedAt);
        builder.HasIndex(ct => new { ct.EmployeeId, ct.IsPaid });
        builder.HasIndex(ct => new { ct.OrderId, ct.IsPaid });

        // =====================
        // RELATIONSHIPS
        // =====================
        builder.HasOne(ct => ct.Employee)
            .WithMany(e => e.CommissionTransactions)
            .HasForeignKey(ct => ct.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ct => ct.Order)
            .WithMany(o => o.CommissionTransactions)
            .HasForeignKey(ct => ct.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        // =====================
        // DEFAULT VALUES
        // =====================
        builder.Property(ct => ct.IsPaid)
            .HasDefaultValue(false);

        builder.Property(ct => ct.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        // =====================
        // QUERY FILTER
        // =====================
        // Only show transactions linked to active orders
        builder.HasQueryFilter(ct => ct.Order != null && !ct.Order.IsDeleted);
    }
}