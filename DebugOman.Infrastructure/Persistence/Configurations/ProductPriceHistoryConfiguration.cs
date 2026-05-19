using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class ProductPriceHistoryConfiguration : IEntityTypeConfiguration<ProductPriceHistory>
    {
        public void Configure(EntityTypeBuilder<ProductPriceHistory> builder)
        {
            builder.HasKey(pph => pph.Id);

            builder.Property(pph => pph.OldPrice)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(pph => pph.NewPrice)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(pph => pph.ChangedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasOne<Product>()
                .WithMany()
                .HasForeignKey(pph => pph.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}