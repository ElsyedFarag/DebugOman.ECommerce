using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class DeliveryNoteItemConfiguration : IEntityTypeConfiguration<DeliveryNoteItem>
    {
        public void Configure(EntityTypeBuilder<DeliveryNoteItem> builder)
        {
            builder.ToTable("DeliveryNoteItems");

            builder.HasKey(dni => dni.Id);

            // ==========================================
            // Identity Column for DeliveryNoteItem
            // ==========================================
            builder.Property(dni => dni.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // ==========================================
            // Indexes
            // ==========================================
            builder.HasIndex(dni => dni.DeliveryNoteId);
            builder.HasIndex(dni => dni.QuotationItemId);
            builder.HasIndex(dni => dni.ProductId);
            builder.HasIndex(dni => dni.ProductSku);
            builder.HasIndex(dni => dni.CreatedAt);

            // ==========================================
            // Foreign Keys
            // ==========================================
            builder.Property(dni => dni.DeliveryNoteId)
                .IsRequired();

            builder.Property(dni => dni.QuotationItemId)
                .IsRequired(false);

            builder.Property(dni => dni.ProductId)
                .IsRequired();

            // ==========================================
            // Relationships
            // ==========================================
            builder.HasOne(dni => dni.DeliveryNote)
                .WithMany(dn => dn.Items)
                .HasForeignKey(dni => dni.DeliveryNoteId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(dni => dni.QuotationItem)
                .WithMany()
                .HasForeignKey(dni => dni.QuotationItemId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(dni => dni.Product)
                .WithMany()
                .HasForeignKey(dni => dni.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // ==========================================
            // Properties
            // ==========================================
            builder.Property(dni => dni.ProductName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(dni => dni.ProductSku)
                .HasMaxLength(50);

            builder.Property(dni => dni.QuantityDelivered)
                .IsRequired()
                .HasDefaultValue(1);

            builder.Property(dni => dni.QuantityRemaining)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(dni => dni.Notes)
                .HasMaxLength(500);

            // Audit fields
            builder.Property(dni => dni.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
}