using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class ProductSupplierConfiguration : IEntityTypeConfiguration<ProductSupplier>
    {
        public void Configure(EntityTypeBuilder<ProductSupplier> builder)
        {
            builder.HasKey(ps => new { ps.ProductId, ps.SupplierId });

            builder.Property(ps => ps.PurchasePrice)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(ps => ps.MinimumOrderQuantity)
                .HasDefaultValue(1);

            builder.Property(ps => ps.LeadTimeDays)
                .HasDefaultValue(1);

            builder.Property(ps => ps.IsPrimary)
                .HasDefaultValue(false);

            builder.Property(ps => ps.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasOne(ps => ps.Product)
                .WithMany(p => p.ProductSuppliers)
                .HasForeignKey(ps => ps.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(ps => ps.Supplier)
                .WithMany(s => s.ProductSuppliers)
                .HasForeignKey(ps => ps.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(ps => ps.IsPrimary);
            builder.HasIndex(ps => ps.PurchasePrice);
        }
    }
}