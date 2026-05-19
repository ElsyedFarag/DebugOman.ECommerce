using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
    {
        public void Configure(EntityTypeBuilder<PurchaseOrderLine> builder)
        {
            builder.ToTable("PurchaseOrderLines");

            builder.HasKey(pol => pol.Id);

            builder.Property(pol => pol.Quantity)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(pol => pol.ReceivedQuantity)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(pol => pol.UnitCost)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(pol => pol.TotalCost)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            // Relationships
            builder.HasOne(pol => pol.PurchaseOrder)
                .WithMany(po => po.PurchaseOrderLines)
                .HasForeignKey(pol => pol.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(pol => pol.Product)
                .WithMany()
                .HasForeignKey(pol => pol.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}