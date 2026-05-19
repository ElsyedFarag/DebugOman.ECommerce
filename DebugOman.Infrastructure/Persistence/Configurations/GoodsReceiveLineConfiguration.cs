using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class GoodsReceiveLineConfiguration : IEntityTypeConfiguration<GoodsReceiveLine>
    {
        public void Configure(EntityTypeBuilder<GoodsReceiveLine> builder)
        {
            builder.ToTable("GoodsReceiveLines");

            builder.HasKey(grl => grl.Id);

            builder.Property(grl => grl.Quantity)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(grl => grl.UnitCost)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(grl => grl.TotalCost)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            // Relationships
            builder.HasOne(grl => grl.GoodsReceiveNote)
                .WithMany(grn => grn.GoodsReceiveLines)
                .HasForeignKey(grl => grl.GoodsReceiveNoteId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(grl => grl.Product)
                .WithMany()
                .HasForeignKey(grl => grl.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}