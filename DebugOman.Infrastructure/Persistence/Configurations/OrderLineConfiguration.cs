using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
    {
        public void Configure(EntityTypeBuilder<OrderLine> builder)
        {
            builder.ToTable("OrderLines");

            // =========================
            // Primary Key
            // =========================
            builder.HasKey(ol => ol.Id);

            // =========================
            // Properties
            // =========================

            builder.Property(ol => ol.OrderId)
                .IsRequired();

            builder.Property(ol => ol.ProductId)
                .HasDefaultValue(0);


            builder.Property(ol => ol.ProductNameSnapshot)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(ol => ol.VariantNameSnapshot)
                .HasMaxLength(200);

            builder.Property(ol => ol.VariantSkuSnapshot)
                .HasMaxLength(50);

            builder.Property(ol => ol.Quantity)
                .IsRequired()
                .HasDefaultValue(1);

            builder.Property(ol => ol.UnitPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(ol => ol.TotalPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(ol => ol.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            // =========================
            // Indexes
            // =========================

            builder.HasIndex(ol => ol.OrderId)
                .HasDatabaseName("IX_OrderLines_OrderId");

            builder.HasIndex(ol => ol.ProductId)
                .HasDatabaseName("IX_OrderLines_ProductId");

            builder.HasIndex(ol => ol.VariantId)
                .HasDatabaseName("IX_OrderLines_VariantId");

            // áÊÍÓíä ÇáÈÍË ÏÇÎá ÇáØáÈ
            builder.HasIndex(ol => new { ol.OrderId, ol.ProductId, ol.VariantId })
                .HasDatabaseName("IX_OrderLines_Order_Product_Variant");

            // =========================
            // Relationships
            // =========================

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