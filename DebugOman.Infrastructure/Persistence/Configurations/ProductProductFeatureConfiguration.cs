using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations;

public class ProductProductFeatureConfiguration : IEntityTypeConfiguration<ProductProductFeature>
{
    public void Configure(EntityTypeBuilder<ProductProductFeature> builder)
    {
        builder.ToTable("ProductProductFeatures");

        builder.HasKey(x => new { x.ProductId, x.FeatureId });

        builder.Property(x => x.Value)
            .HasMaxLength(100);

        builder.HasOne(x => x.Product)
            .WithMany(p => p.Features)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Feature)
            .WithMany(f => f.Products)
            .HasForeignKey(x => x.FeatureId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
