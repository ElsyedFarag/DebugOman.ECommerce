using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
    {
        public void Configure(EntityTypeBuilder<Quotation> builder)
        {
            builder.ToTable("Quotations");

            builder.HasKey(q => q.Id);

            // ==========================================
            // Identity Column for Quotation
            // ==========================================
            builder.Property(q => q.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // Indexes
            builder.HasIndex(q => q.QuotationNumber).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(q => q.CustomerId);
            builder.HasIndex(q => q.SalesPersonId);
            builder.HasIndex(q => q.Status);
            builder.HasIndex(q => q.Type);
            builder.HasIndex(q => q.QuotationDate);
            builder.HasIndex(q => q.ValidUntil);
            builder.HasIndex(q => q.IsDeleted);
            builder.HasIndex(q => q.CreatedAt);

            // Properties
            builder.Property(q => q.QuotationNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(q => q.Type)
                .IsRequired()
                .HasDefaultValue(QuotationType.Standard);

            builder.Property(s=>s.DeliveryStatus)
                .HasMaxLength(100);

            builder.Property(q => q.CustomerId)
                .IsRequired();

            builder.Property(q => q.SalesPersonId)
                .IsRequired(false);

            // Date properties
            builder.Property(q => q.QuotationDate)
                .IsRequired()
                .HasColumnType("datetime2");

            builder.Property(q => q.ValidUntil)
                .IsRequired()
                .HasColumnType("datetime2");

            builder.Property(q => q.SentDate)
                .HasColumnType("datetime2");

            builder.Property(q => q.AcceptedDate)
                .HasColumnType("datetime2");
            
            builder.Property(q => q.RejectedDate)
                .HasColumnType("datetime2");

            builder.Property(q => q.ExpiryDate)
                .HasColumnType("datetime2");

            // Status - convert enum to int
            builder.Property(q => q.Status)
                .IsRequired()
                .HasConversion<int>();

            // Financial properties
            builder.Property(q => q.Subtotal)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(q => q.DiscountAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(q => q.DiscountPercentage)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            builder.Property(q => q.TaxAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(q => q.TaxRate)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(15);

            builder.Property(q => q.ShippingCost)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(q => q.TotalAmount)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            // Notes
            builder.Property(q => q.CustomerNotes)
                .HasMaxLength(500);

            builder.Property(q => q.InternalNotes)
                .HasMaxLength(500);

            builder.Property(q => q.TermsAndConditions)
                .HasMaxLength(1000);

            builder.Property(q => q.PaymentTerms)
                .HasMaxLength(200);

            builder.Property(q => q.DeliveryTerms)
                .HasMaxLength(200);

            builder.Property(q => q.DeliveryAddress)
                .HasMaxLength(200);

            // Soft delete and audit fields
            builder.Property(q => q.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(q => q.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(q => q.DeletedAt)
                .HasColumnType("datetime2");

            builder.Property(q => q.CreatedBy)
                .HasMaxLength(100);

            builder.Property(q => q.UpdatedBy)
                .HasMaxLength(100);

            builder.Property(q => q.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(q => q.UpdatedAt)
                .HasColumnType("datetime2");

            // Query filter for soft delete
            builder.HasQueryFilter(q => !q.IsDeleted);

            // Relationships
            builder.HasOne(q => q.Customer)
                .WithMany()
                .HasForeignKey(q => q.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(q => q.SalesPerson)
                .WithMany()
                .HasForeignKey(q => q.SalesPersonId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}