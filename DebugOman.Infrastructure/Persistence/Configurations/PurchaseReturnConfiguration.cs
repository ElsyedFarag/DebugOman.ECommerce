using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturn>
    {
        public void Configure(EntityTypeBuilder<PurchaseReturn> builder)
        {
            builder.ToTable("PurchaseReturns");

            builder.HasKey(pr => pr.Id);

            builder.Property(pr => pr.ReturnDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(pr => pr.Reason)
                .HasMaxLength(500);

            builder.Property(pr => pr.TotalAmount)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            // Relationships
            builder.HasOne(pr => pr.PurchaseOrder)
                .WithMany()
                .HasForeignKey(pr => pr.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(pr => pr.PurchaseReturnLines)
                .WithOne(prl => prl.PurchaseReturn)
                .HasForeignKey(prl => prl.PurchaseReturnId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}