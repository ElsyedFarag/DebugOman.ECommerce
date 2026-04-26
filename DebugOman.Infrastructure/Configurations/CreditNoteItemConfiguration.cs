using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class CreditNoteItemConfiguration : IEntityTypeConfiguration<CreditNoteItem>
    {
        public void Configure(EntityTypeBuilder<CreditNoteItem> builder)
        {
            builder.ToTable("CreditNoteItems");

            builder.HasKey(cni => cni.Id);

            // ==========================================
            // Identity Column for CreditNoteItem
            // ==========================================
            builder.Property(cni => cni.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // ==========================================
            // Indexes
            // ==========================================
            builder.HasIndex(cni => cni.CreditNoteId);
            builder.HasIndex(cni => cni.QuotationItemId);
            builder.HasIndex(cni => cni.DeliveryNoteItemId);
            builder.HasIndex(cni => cni.ProductId);
            builder.HasIndex(cni => cni.CreatedAt);

            // ==========================================
            // Foreign Keys
            // ==========================================
            builder.Property(cni => cni.CreditNoteId)
                .IsRequired();

            builder.Property(cni => cni.QuotationItemId)
                .IsRequired(false);

            builder.Property(cni => cni.DeliveryNoteItemId)
                .IsRequired(false);

            builder.Property(cni => cni.ProductId)
                .IsRequired();

            // ==========================================
            // Relationships
            // ==========================================
            builder.HasOne(cni => cni.CreditNote)
                .WithMany(cn => cn.Items)
                .HasForeignKey(cni => cni.CreditNoteId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(cni => cni.QuotationItem)
                .WithMany()
                .HasForeignKey(cni => cni.QuotationItemId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(cni => cni.DeliveryNoteItem)
                .WithMany()
                .HasForeignKey(cni => cni.DeliveryNoteItemId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(cni => cni.Product)
                .WithMany()
                .HasForeignKey(cni => cni.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // ==========================================
            // Properties
            // ==========================================
            builder.Property(cni => cni.ProductName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(cni => cni.Quantity)
                .IsRequired()
                .HasDefaultValue(1);

            builder.Property(cni => cni.UnitPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(cni => cni.ReturnReason)
                .HasMaxLength(500);

            // Audit fields
            builder.Property(cni => cni.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
}