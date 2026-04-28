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

            builder.HasKey(o => o.Id);

            // =========================
            // Properties
            // =========================
            builder.Property(o => o.OrderNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(o => o.Source)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(o => o.Status)
                .HasConversion<int>()
                .IsRequired()
                .HasDefaultValue(OrderStatus.Pending);

            builder.Property(o => o.PaymentStatus)
                .HasConversion<int>()
                .IsRequired()
                .HasDefaultValue(PaymentStatus.Pending);

            builder.Property(o => o.OrderDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(o => o.CashierCommission)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.AppliedCommissionRate)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            // Money Properties
            builder.Property(o => o.SubTotal)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.Discount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.Tax)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.ShippingCost)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.TotalAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(o => o.PaymentMethod)
                .HasMaxLength(50)
                .IsRequired(false);

            builder.Property(o => o.ShippingMethod)
                .HasMaxLength(50)
                .IsRequired(false);

            builder.Property(o => o.ShippedDate)
                .IsRequired(false);

            builder.Property(o => o.DeliveredDate)
                .IsRequired(false);

            builder.Property(o => o.Notes)
                .HasMaxLength(500)
                .IsRequired(false);

            builder.Property(o => o.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(o => o.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(o => o.DeletedAt)
                .IsRequired(false);

            builder.Property(o => o.UpdatedAt)
                .IsRequired(false);

            // =========================
            // Indexes
            // =========================
            builder.HasIndex(o => o.OrderNumber)
                .IsUnique()
                .HasDatabaseName("IX_Orders_OrderNumber");

            builder.HasIndex(o => o.Status)
                .HasDatabaseName("IX_Orders_Status");

            builder.HasIndex(o => o.PaymentStatus)
                .HasDatabaseName("IX_Orders_PaymentStatus");

            builder.HasIndex(o => o.OrderDate)
                .HasDatabaseName("IX_Orders_OrderDate");

            builder.HasIndex(o => o.CustomerId)
                .HasDatabaseName("IX_Orders_CustomerId");

            builder.HasIndex(o => o.CashierId)
                .HasDatabaseName("IX_Orders_CashierId");

            builder.HasIndex(o => o.Source)
                .HasDatabaseName("IX_Orders_Source");

            // Composite indexes for common queries
            builder.HasIndex(o => new { o.Status, o.OrderDate })
                .HasDatabaseName("IX_Orders_Status_OrderDate");

            builder.HasIndex(o => new { o.CustomerId, o.OrderDate })
                .HasDatabaseName("IX_Orders_CustomerId_OrderDate");

            builder.HasIndex(o => new { o.PaymentStatus, o.OrderDate })
                .HasDatabaseName("IX_Orders_PaymentStatus_OrderDate");

            // =========================
            // Relationships
            // =========================
            builder.HasOne(o => o.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Cashier)
                .WithMany()
                .HasForeignKey(o => o.CashierId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(o => o.OrderLines)
                .WithOne(ol => ol.Order)
                .HasForeignKey(ol => ol.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(o => o.Invoices)
                .WithOne(i => i.Order)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(o => o.CommissionTransactions)
                .WithOne()
                .HasForeignKey(ct => ct.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // Soft Delete Filter
            // =========================
            builder.HasQueryFilter(o => !o.IsDeleted);
        }
    }
}