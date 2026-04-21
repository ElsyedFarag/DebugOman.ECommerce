using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
    {
        public void Configure(EntityTypeBuilder<OrderLine> builder)
        {
            builder.ToTable("OrderLines");

            builder.HasKey(ol => ol.Id);

            builder.Property(ol => ol.OrderId)
                .IsRequired();

            builder.Property(ol => ol.ProductId)
                .IsRequired();

            builder.Property(ol => ol.Quantity)
                .IsRequired()
                .HasDefaultValue(1);

            builder.Property(ol => ol.UnitPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(ol => ol.TotalPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            // Indexes
            builder.HasIndex(ol => ol.OrderId)
                .HasDatabaseName("IX_OrderLines_OrderId");

            builder.HasIndex(ol => ol.ProductId)
                .HasDatabaseName("IX_OrderLines_ProductId");

            // Relationships
            builder.HasOne(ol => ol.Order)
                .WithMany(o => o.OrderLines)
                .HasForeignKey(ol => ol.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(ol => ol.Product)
                .WithMany()
                .HasForeignKey(ol => ol.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}