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

            builder.Property(o => o.OrderNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(o => o.OrderNumber).IsUnique();

            builder.Property(o => o.Source)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(o => o.Status)
                .HasConversion<int>()
                .HasDefaultValue(OrderStatus.Pending);

            builder.Property(o => o.PaymentStatus)
                .HasConversion<int>()
                .HasDefaultValue(PaymentStatus.Pending);

            builder.Property(o => o.OrderDate)
                .HasDefaultValueSql("GETUTCDATE()");

            // MONEY
            builder.Property(o => o.SubTotal).HasColumnType("decimal(18,2)");
            builder.Property(o => o.Discount).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.Tax).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.ShippingCost).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");

            // RELATIONS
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

            // SOFT DELETE
            builder.HasQueryFilter(o => !o.IsDeleted);
        }
    }
    public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.ToTable("Invoices");

            builder.HasKey(i => i.Id);

            builder.Property(i => i.InvoiceNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(i => i.InvoiceNumber).IsUnique();

            builder.Property(i => i.InvoiceDate)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(i => i.Status)
                .HasConversion<int>()
                .HasDefaultValue(InvoiceStatus.Draft);

            builder.Property(i => i.PaymentStatus)
                .HasConversion<int>()
                .HasDefaultValue(PaymentStatus.Pending);

            // MONEY
            builder.Property(i => i.SubTotal).HasColumnType("decimal(18,2)");
            builder.Property(i => i.Discount).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(i => i.Tax).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(i => i.ShippingCost).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Property(i => i.PaidAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0);

            // RELATIONS
            builder.HasOne(i => i.Order)
                .WithMany(o => o.Invoices)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(i => i.Customer)
                .WithMany()
                .HasForeignKey(i => i.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(i => i.Cashier)
                .WithMany()
                .HasForeignKey(i => i.CashierId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(i => i.InvoiceItems)
                .WithOne(ii => ii.Invoice)
                .HasForeignKey(ii => ii.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(i => i.Payments)
                .WithOne(p => p.Invoice)
                .HasForeignKey(p => p.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            // PERFORMANCE
            builder.HasIndex(i => i.InvoiceDate);
            builder.HasIndex(i => i.Status);
            builder.HasIndex(i => i.CustomerId);

            // SOFT DELETE
            builder.Property<bool>("IsDeleted").HasDefaultValue(false);
            builder.HasQueryFilter(i => EF.Property<bool>(i, "IsDeleted") == false);
        }
    }
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Amount)
                .HasColumnType("decimal(18,2)");

            builder.Property(p => p.Status)
                .HasConversion<int>();

            builder.Property(p => p.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(p => p.InvoiceId);
            builder.HasIndex(p => p.PaymentDate);
            builder.HasIndex(p => p.Status);

            builder.HasOne(p => p.PaymentMethod)
                .WithMany(pm => pm.Payments)
                .HasForeignKey(p => p.PaymentMethodId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
    {
        public void Configure(EntityTypeBuilder<PaymentMethod> builder)
        {
            builder.ToTable("PaymentMethods");

            builder.HasKey(pm => pm.Id);

            builder.Property(pm => pm.Name)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(pm => pm.Name).IsUnique();

            builder.Property(pm => pm.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasData(
                new PaymentMethod { Id = 1, Name = "Cash", IsActive = true, DisplayOrder = 1 },
                new PaymentMethod { Id = 2, Name = "Card", IsActive = true, DisplayOrder = 2 },
                new PaymentMethod { Id = 3, Name = "Bank Transfer", IsActive = true, DisplayOrder = 3 },
                new PaymentMethod { Id = 4, Name = "Stripe", IsActive = true, DisplayOrder = 4, Gateway = "Stripe" },
                new PaymentMethod { Id = 5, Name = "Thawani", IsActive = true, DisplayOrder = 5, Gateway = "Thawani" }
            );
        }
    }
}