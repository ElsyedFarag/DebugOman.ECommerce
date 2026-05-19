using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
    {
        public void Configure(EntityTypeBuilder<InventoryMovement> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.Quantity)
                .IsRequired();

            builder.Property(i => i.MovementType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(i => i.Reference)
                .HasMaxLength(100);

            builder.Property(i => i.Reason)
                .HasMaxLength(500);

            builder.Property(i => i.MovementDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(i => i.CreatedBy)
                .HasMaxLength(100);

            builder.HasIndex(i => new { i.ProductId, i.MovementType });

            builder.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservation>
    {
        public void Configure(EntityTypeBuilder<InventoryReservation> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.Quantity)
                .IsRequired();

            builder.Property(i => i.Reference)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(i => i.Action)
                .HasMaxLength(50);

            builder.Property(i => i.ReservationDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(i => i.IsReleased)
                .HasDefaultValue(false);

            builder.HasIndex(i => new { i.ProductId, i.Reference });

            builder.HasIndex(i => i.ExpiryDate);

            builder.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
    public class InventorySaleConfiguration : IEntityTypeConfiguration<InventorySale>
    {
        public void Configure(EntityTypeBuilder<InventorySale> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.Quantity)
                .IsRequired();

            builder.Property(i => i.OrderReference)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(i => i.SaleDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(i => new { i.ProductId, i.OrderReference });

            builder.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}