using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
    {
        public void Configure(EntityTypeBuilder<ProductVariant> builder)
        {
            builder.HasKey(pv => pv.Id);

            builder.Property(pv => pv.Sku)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(pv => pv.Sku)
                .IsUnique();

            builder.Property(pv => pv.VariantName)
                .HasMaxLength(200);

            builder.Property(pv => pv.AttributesJson)
                .HasMaxLength(2000);

            builder.Property(pv => pv.PriceAdjustment)
                .HasPrecision(18, 2);

            builder.Property(pv => pv.ImageUrl)
                .HasMaxLength(500);

            builder.HasOne(pv => pv.Product)
                .WithMany(p => p.Variants)
                .HasForeignKey(pv => pv.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
