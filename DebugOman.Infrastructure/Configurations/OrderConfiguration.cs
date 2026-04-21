using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("Orders");

            // =====================
            // KEY
            // =====================
            builder.HasKey(o => o.Id);

            // =====================
            // ORDER NUMBER
            // =====================
            builder.Property(o => o.OrderNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(o => o.OrderNumber)
                .IsUnique();

            // =====================
            // SOURCE
            // =====================
            builder.Property(o => o.Source)
                .IsRequired()
                .HasConversion<int>();

            // =====================
            // CUSTOMER
            // =====================
            builder.HasOne(o => o.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(o => o.CustomerId);

            // =====================
            // CASHIER (EMPLOYEE)
            // =====================
            builder.HasOne(o => o.Cashier)
                .WithMany()
                .HasForeignKey(o => o.CashierId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(o => o.CashierId);

            // =====================
            // COMMISSION FIELDS
            // =====================
            builder.Property(o => o.CashierCommission)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.AppliedCommissionRate)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            // =====================
            // STATUS
            // =====================
            builder.Property(o => o.Status)
                .IsRequired()
                .HasConversion<int>()
                .HasDefaultValue(OrderStatus.Pending);

            builder.HasIndex(o => o.Status);

            // =====================
            // PAYMENT STATUS
            // =====================
            builder.Property(o => o.PaymentStatus)
                .IsRequired()
                .HasConversion<int>()
                .HasDefaultValue(PaymentStatus.Pending);

            builder.HasIndex(o => o.PaymentStatus);

            // =====================
            // ORDER DATE
            // =====================
            builder.Property(o => o.OrderDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(o => o.OrderDate);

            // =====================
            // MONEY FIELDS
            // =====================
            builder.Property(o => o.SubTotal).HasColumnType("decimal(18,2)");
            builder.Property(o => o.Discount).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.Tax).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.ShippingCost).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");

            // =====================
            // OPTIONAL FIELDS
            // =====================
            builder.Property(o => o.PaymentMethod).HasMaxLength(50);
            builder.Property(o => o.ShippingMethod).HasMaxLength(50);
            builder.Property(o => o.Notes).HasMaxLength(500);

            builder.Property(o => o.ShippedDate);
            builder.Property(o => o.DeliveredDate);

            // =====================
            // SOFT DELETE
            // =====================
            builder.Property(o => o.IsDeleted)
                .HasDefaultValue(false);

            builder.HasQueryFilter(o => !o.IsDeleted);

            // =====================
            // AUDIT
            // =====================
            builder.Property(o => o.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(o => o.UpdatedAt);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasMany(o => o.OrderLines)
                .WithOne(ol => ol.Order)
                .HasForeignKey(ol => ol.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================
            // COMMISSION TRANSACTIONS
            // =====================
            builder.HasMany(o => o.CommissionTransactions)
                .WithOne(ct => ct.Order)
                .HasForeignKey(ct => ct.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}