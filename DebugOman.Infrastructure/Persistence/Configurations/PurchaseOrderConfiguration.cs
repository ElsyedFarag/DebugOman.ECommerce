using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
    {
        public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
        {
            builder.ToTable("PurchaseOrders");

            builder.HasKey(po => po.Id);

            builder.Property(po => po.PONumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(po => po.PONumber)
                .IsUnique();

            builder.Property(po => po.Status)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue(PurchaseOrderStatus.Draft);

            builder.Property(po => po.OrderDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(po => po.SubTotal)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(po => po.Tax)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(po => po.TotalAmount)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(po => po.Notes)
                .HasMaxLength(500);

            builder.Property(po => po.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

          
            builder.HasMany(po => po.PurchaseOrderLines)
                .WithOne(po => po.PurchaseOrder)
                .HasForeignKey(po => po.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}