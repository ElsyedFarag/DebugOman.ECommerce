using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class GoodsReceiveNoteConfiguration : IEntityTypeConfiguration<GoodsReceiveNote>
    {
        public void Configure(EntityTypeBuilder<GoodsReceiveNote> builder)
        {
            builder.ToTable("GoodsReceiveNotes");

            builder.HasKey(grn => grn.Id);

            builder.Property(grn => grn.ReceiveDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(grn => grn.ReceivedBy)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(grn => grn.Status)
                        .IsRequired()
                        .HasConversion<int>()
                        .HasDefaultValue(GoodsReceiveStatus.Draft);


            // Relationships
            builder.HasOne(grn => grn.PurchaseOrder)
                .WithMany()
                .HasForeignKey(grn => grn.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(grn => grn.GoodsReceiveLines)
                .WithOne(grl => grl.GoodsReceiveNote)
                .HasForeignKey(grl => grl.GoodsReceiveNoteId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}