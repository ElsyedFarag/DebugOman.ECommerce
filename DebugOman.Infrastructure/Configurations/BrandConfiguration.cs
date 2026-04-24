using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class BrandConfiguration : IEntityTypeConfiguration<Brand>
    {
        public void Configure(EntityTypeBuilder<Brand> builder)
        {
            // Primary Key
            builder.HasKey(b => b.Id);

            // Properties Configuration
            builder.Property(b => b.Name)
                .IsRequired()
                .HasMaxLength(150)
                .HasColumnName("Name")
                .HasColumnType("nvarchar(150)");

            builder.Property(b => b.Slug)
                .IsRequired()
                .HasMaxLength(150)
                .HasColumnName("Slug")
                .HasColumnType("nvarchar(150)");

            builder.Property(b => b.Logo)
                .HasMaxLength(500)
                .HasColumnName("Logo")
                .HasColumnType("nvarchar(500)");

            builder.Property(b => b.Description)
                .HasMaxLength(1000)
                .HasColumnName("Description")
                .HasColumnType("nvarchar(1000)");

            // SEO Fields
            builder.Property(b => b.MetaTitle)
                .HasMaxLength(160)
                .HasColumnName("MetaTitle")
                .HasColumnType("nvarchar(160)");

            builder.Property(b => b.MetaDescription)
                .HasMaxLength(320)
                .HasColumnName("MetaDescription")
                .HasColumnType("nvarchar(320)");

            builder.Property(b => b.MetaKeywords)
                .HasMaxLength(150)
                .HasColumnName("MetaKeywords")
                .HasColumnType("nvarchar(150)");

            // Status Fields
            builder.Property(b => b.IsActive)
                .IsRequired()
                .HasDefaultValue(true)
                .HasColumnName("IsActive");

            builder.Property(b => b.IsFeatured)
                .IsRequired()
                .HasDefaultValue(false)
                .HasColumnName("IsFeatured");

            // Display Order
            builder.Property(b => b.DisplayOrder)
                .IsRequired()
                .HasDefaultValue(0)
                .HasColumnName("DisplayOrder");

            // Canonical URL
            builder.Property(b => b.CanonicalUrl)
                .HasMaxLength(255)
                .HasColumnName("CanonicalUrl")
                .HasColumnType("nvarchar(255)");

            // Timestamps
            builder.Property(b => b.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()")
                .HasColumnName("CreatedAt");

            builder.Property(b => b.UpdatedAt)
                .HasColumnName("UpdatedAt");

            builder.Property(b => b.CreatedBy)
                .HasMaxLength(100)
                .HasColumnName("CreatedBy")
                .HasColumnType("nvarchar(100)");

            builder.Property(b => b.UpdatedBy)
                .HasMaxLength(100)
                .HasColumnName("UpdatedBy")
                .HasColumnType("nvarchar(100)");

            // Contact Information
            builder.Property(b => b.Website)
                .HasMaxLength(255)
                .HasColumnName("Website")
                .HasColumnType("nvarchar(255)");

            builder.Property(b => b.Email)
                .HasMaxLength(255)
                .HasColumnName("Email")
                .HasColumnType("nvarchar(255)");

            builder.Property(b => b.Phone)
                .HasMaxLength(50)
                .HasColumnName("Phone")
                .HasColumnType("nvarchar(50)");

            builder.Property(b => b.Address)
                .HasMaxLength(500)
                .HasColumnName("Address")
                .HasColumnType("nvarchar(500)");

            // Additional Fields
            builder.Property(b => b.ViewCount)
                .IsRequired()
                .HasDefaultValue(0)
                .HasColumnName("ViewCount");

            builder.Property(b => b.ShortDescription)
                .HasMaxLength(300)
                .HasColumnName("ShortDescription")
                .HasColumnType("nvarchar(300)");

            builder.Property(b => b.BannerImage)
                .HasMaxLength(500)
                .HasColumnName("BannerImage")
                .HasColumnType("nvarchar(500)");

            builder.Property(b => b.AdditionalData)
                .HasColumnName("AdditionalData")
                .HasColumnType("nvarchar(max)");

            // Indexes
            builder.HasIndex(b => b.Slug)
                .IsUnique()
                .HasDatabaseName("IX_Brands_Slug");

            builder.HasIndex(b => b.Name)
                .HasDatabaseName("IX_Brands_Name");

            builder.HasIndex(b => b.IsActive)
                .HasDatabaseName("IX_Brands_IsActive");

            builder.HasIndex(b => b.IsFeatured)
                .HasDatabaseName("IX_Brands_IsFeatured");

            builder.HasIndex(b => b.DisplayOrder)
                .HasDatabaseName("IX_Brands_DisplayOrder");

            builder.HasIndex(b => b.CreatedAt)
                .HasDatabaseName("IX_Brands_CreatedAt");

            // Composite Index for Search
            builder.HasIndex(b => new { b.Name, b.Slug, b.IsActive })
                .HasDatabaseName("IX_Brands_Search");

            // Relationships
            builder.HasMany(b => b.Products)
                .WithOne(p => p.Brand)
                .HasForeignKey(p => p.BrandId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Products_Brands");

        }
    }
}