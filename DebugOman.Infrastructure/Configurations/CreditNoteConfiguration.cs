using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class CreditNoteConfiguration : IEntityTypeConfiguration<CreditNote>
    {
        public void Configure(EntityTypeBuilder<CreditNote> builder)
        {
            builder.ToTable("CreditNotes");

            builder.HasKey(cn => cn.Id);

            // ==========================================
            // Identity Column for CreditNote
            // ==========================================
            builder.Property(cn => cn.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // ==========================================
            // Indexes
            // ==========================================
            builder.HasIndex(cn => cn.CreditNoteNumber).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(cn => cn.QuotationId);
            builder.HasIndex(cn => cn.DeliveryNoteId);
            builder.HasIndex(cn => cn.CustomerId);
            builder.HasIndex(cn => cn.CreditNoteType);
            builder.HasIndex(cn => cn.Status);
            builder.HasIndex(cn => cn.CreditNoteDate);
            builder.HasIndex(cn => cn.TotalCreditAmount);
            builder.HasIndex(cn => cn.IsDeleted);
            builder.HasIndex(cn => cn.CreatedAt);

            // ==========================================
            // Properties
            // ==========================================
            builder.Property(cn => cn.CreditNoteNumber)
                .IsRequired()
                .HasMaxLength(50);

            // Credit Note Type - convert enum to int
            builder.Property(cn => cn.CreditNoteType)
                .IsRequired()
                .HasConversion<int>()
                .HasDefaultValue(CreditNoteType.Return);

            // Foreign Keys
            builder.Property(cn => cn.QuotationId)
                .IsRequired(false);

            builder.Property(cn => cn.DeliveryNoteId)
                .IsRequired(false);

            builder.Property(cn => cn.CustomerId)
                .IsRequired();

            // Date properties
            builder.Property(cn => cn.CreditNoteDate)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(cn => cn.ApprovedAt)
                .HasColumnType("datetime2");

            // Financial properties
            builder.Property(cn => cn.TotalCreditAmount)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(cn => cn.TaxAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(cn => cn.TaxRate)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(15);

            // Reason and Notes
            builder.Property(cn => cn.Reason)
                .HasMaxLength(500);

            // Status - convert enum to int
            builder.Property(cn => cn.Status)
                .IsRequired()
                .HasConversion<int>()
                .HasDefaultValue(CreditNoteStatus.Pending);

            // Approval
            builder.Property(cn => cn.ApprovedBy)
                .HasMaxLength(100);

            // Soft delete and audit fields
            builder.Property(cn => cn.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(cn => cn.DeletedAt)
                .HasColumnType("datetime2");

            builder.Property(cn => cn.CreatedBy)
                .HasMaxLength(100);

            builder.Property(cn => cn.UpdatedBy)
                .HasMaxLength(100);

            builder.Property(cn => cn.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(cn => cn.UpdatedAt)
                .HasColumnType("datetime2");

            // ==========================================
            // Query filter for soft delete
            // ==========================================
            builder.HasQueryFilter(cn => !cn.IsDeleted);

            // ==========================================
            // Relationships
            // ==========================================
            builder.HasOne(cn => cn.Quotation)
                .WithMany()
                .HasForeignKey(cn => cn.QuotationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(cn => cn.DeliveryNote)
                .WithMany()
                .HasForeignKey(cn => cn.DeliveryNoteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(cn => cn.Customer)
                .WithMany()
                .HasForeignKey(cn => cn.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}