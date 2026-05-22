using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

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
            .HasConversion<string>()
            .IsRequired();

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasDefaultValue(OrderStatus.Pending);

        builder.Property(o => o.PaymentStatus)
     .HasConversion<string>()
     .IsRequired()
     .HasDefaultValue(PaymentStatus.Pending);

        builder.Property(o => o.OrderDate)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // =========================
        // Customer Info (Missing before)
        // =========================
        builder.Property(o => o.CustomerName)
            .HasMaxLength(200)
            .IsRequired(false);

        builder.Property(o => o.CustomerEmail)
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(o => o.CustomerPhone)
            .HasMaxLength(20)
            .IsRequired(false);

        // =========================
        // Shipping Address (Missing before)
        // =========================
        builder.Property(o => o.ShippingAddress)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(o => o.ShippingCity)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(o => o.ShippingState)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(o => o.ShippingZipCode)
            .HasMaxLength(20)
            .IsRequired(false);

        //===============================
        // Coupon Code
        //===============================

        builder.Property(o => o.CouponCode)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(o => o.CouponDiscountAmount)
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        // =========================
        // Commission
        // =========================
        builder.Property(o => o.CashierCommission)
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(o => o.AppliedCommissionRate)
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(0);

        // =========================
        // Money Properties
        // =========================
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

        // =========================
        // Other Fields
        // =========================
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

        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.PaymentStatus);
        builder.HasIndex(o => o.OrderDate);
        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => o.CashierId);
        builder.HasIndex(o => o.Source);

        builder.HasIndex(o => new { o.Status, o.OrderDate });
        builder.HasIndex(o => new { o.CustomerId, o.OrderDate });
        builder.HasIndex(o => new { o.PaymentStatus, o.OrderDate });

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
        // Soft Delete
        // =========================
        builder.HasQueryFilter(o => !o.IsDeleted);
    }
}