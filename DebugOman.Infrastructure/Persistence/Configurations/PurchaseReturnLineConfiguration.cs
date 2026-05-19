using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class PurchaseReturnLineConfiguration : IEntityTypeConfiguration<PurchaseReturnLine>
    {
        public void Configure(EntityTypeBuilder<PurchaseReturnLine> builder)
        {
            builder.ToTable("PurchaseReturnLines");

            builder.HasKey(prl => prl.Id);

            builder.Property(prl => prl.Quantity)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(prl => prl.UnitCost)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(prl => prl.TotalCost)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            // Relationships
            builder.HasOne(prl => prl.PurchaseReturn)
                .WithMany(pr => pr.PurchaseReturnLines)
                .HasForeignKey(prl => prl.PurchaseReturnId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(prl => prl.Product)
                .WithMany()
                .HasForeignKey(prl => prl.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}