using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class QuotationItemConfiguration : IEntityTypeConfiguration<QuotationItem>
    {
        public void Configure(EntityTypeBuilder<QuotationItem> builder)
        {
            builder.ToTable("QuotationItems");

            builder.HasKey(qi => qi.Id);

            // ==========================================
            // Identity Column for QuotationItem
            // ==========================================
            builder.Property(qi => qi.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // Indexes
            builder.HasIndex(qi => qi.QuotationId);
            builder.HasIndex(qi => qi.ProductId);
            builder.HasIndex(qi => qi.ProductSku);
            builder.HasIndex(qi => qi.CreatedAt);

            // Foreign Key
            builder.Property(qi => qi.QuotationId)
                .IsRequired();

            builder.Property(qi => qi.ProductId)
                .IsRequired(false);

            // Relationship with Quotation
            builder.HasOne(qi => qi.Quotation)
                .WithMany(q => q.Items)
                .HasForeignKey(qi => qi.QuotationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship with Product
            builder.HasOne(qi => qi.Product)
                .WithMany()
                .HasForeignKey(qi => qi.ProductId)
                .OnDelete(DeleteBehavior.SetNull);

            // Properties
            builder.Property(qi => qi.ProductName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(qi => qi.ProductSku)
                .HasMaxLength(50);

            builder.Property(qi => qi.ProductDescription)
                .HasMaxLength(500);

            builder.Property(qi => qi.Quantity)
                .IsRequired()
                .HasDefaultValue(1);

            builder.Property(qi => qi.UnitPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(qi => qi.DiscountPerUnit)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(qi => qi.LineDiscountPercentage)
                .HasColumnType("decimal(5,2)")
                .HasDefaultValue(0);

            builder.Property(qi => qi.LineDiscountAmount)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(qi => qi.Notes)
                .HasMaxLength(500);

            // Audit fields
            builder.Property(qi => qi.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(qi => qi.UpdatedAt)
                .HasColumnType("datetime2");
        }
    }
}