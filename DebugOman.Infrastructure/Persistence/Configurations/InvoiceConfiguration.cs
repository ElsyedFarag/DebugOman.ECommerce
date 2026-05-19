using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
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

            builder.Property(builder => builder.DueDate)
                .HasDefaultValueSql("DATEADD(DAY, 7, GETUTCDATE())");

            builder.Property(i => i.Status)
                .HasConversion<string>()
                .HasDefaultValue(InvoiceStatus.Draft);

            builder.Property(i => i.PaymentStatus)
                .HasConversion<string>()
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
}