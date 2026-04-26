using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class DeliveryNoteConfiguration : IEntityTypeConfiguration<DeliveryNote>
    {
        public void Configure(EntityTypeBuilder<DeliveryNote> builder)
        {
            builder.ToTable("DeliveryNotes");

            builder.HasKey(dn => dn.Id);

            // ==========================================
            // Identity Column for DeliveryNote
            // ==========================================
            builder.Property(dn => dn.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // ==========================================
            // Indexes
            // ==========================================
            builder.HasIndex(dn => dn.DeliveryNoteNumber).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(dn => dn.QuotationId);
            builder.HasIndex(dn => dn.CustomerId);
            builder.HasIndex(dn => dn.PreparedById);
            builder.HasIndex(dn => dn.Status);
            builder.HasIndex(dn => dn.DeliveryDate);
            builder.HasIndex(dn => dn.ExpectedDeliveryDate);
            builder.HasIndex(dn => dn.TrackingNumber);
            builder.HasIndex(dn => dn.IsDeleted);
            builder.HasIndex(dn => dn.CreatedAt);

            // ==========================================
            // Properties
            // ==========================================
            builder.Property(dn => dn.DeliveryNoteNumber)
                .IsRequired()
                .HasMaxLength(50);

            // Foreign Keys
            builder.Property(dn => dn.QuotationId)
                .IsRequired(false);

            builder.Property(dn => dn.CustomerId)
                .IsRequired();

            builder.Property(dn => dn.PreparedById)
                .IsRequired(false);

            // Date properties
            builder.Property(dn => dn.DeliveryDate)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(dn => dn.ExpectedDeliveryDate)
                .HasColumnType("datetime2");

            builder.Property(dn => dn.ReceivedAt)
                .HasColumnType("datetime2");

            // Address and Tracking
            builder.Property(dn => dn.ShippingAddress)
                .HasMaxLength(500);

            builder.Property(dn => dn.TrackingNumber)
                .HasMaxLength(200);

            builder.Property(dn => dn.Carrier)
                .HasMaxLength(100);

            // Status - convert enum to int
            builder.Property(dn => dn.Status)
                .IsRequired()
                .HasConversion<int>()
                .HasDefaultValue(DeliveryNoteStatus.Pending);

            // Notes
            builder.Property(dn => dn.Notes)
                .HasMaxLength(500);

            // Flags
            builder.Property(dn => dn.IsFullyDelivered)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(dn => dn.ReceivedBy)
                .HasMaxLength(200);

            // Soft delete and audit fields
            builder.Property(dn => dn.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(dn => dn.DeletedAt)
                .HasColumnType("datetime2");

            builder.Property(dn => dn.CreatedBy)
                .HasMaxLength(100);

            builder.Property(dn => dn.UpdatedBy)
                .HasMaxLength(100);

            builder.Property(dn => dn.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(dn => dn.UpdatedAt)
                .HasColumnType("datetime2");

            // ==========================================
            // Query filter for soft delete
            // ==========================================
            builder.HasQueryFilter(dn => !dn.IsDeleted);

            // ==========================================
            // Relationships
            // ==========================================
            builder.HasOne(dn => dn.Quotation)
                .WithMany()
                .HasForeignKey(dn => dn.QuotationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(dn => dn.Customer)
                .WithMany()
                .HasForeignKey(dn => dn.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(dn => dn.PreparedBy)
                .WithMany()
                .HasForeignKey(dn => dn.PreparedById)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}