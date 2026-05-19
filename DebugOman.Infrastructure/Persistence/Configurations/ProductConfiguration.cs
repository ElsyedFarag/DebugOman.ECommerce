using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(p => p.Id);

            // ========================
            // Basic Properties
            // ========================

            builder.Property(p => p.Sku)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(p => p.Sku)
                .IsUnique();

            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(p => p.Slug)
                .IsRequired()
                .HasMaxLength(250);

            builder.HasIndex(p => p.Slug)
                .IsUnique();

            builder.Property(p => p.ShortDescription)
                .HasMaxLength(500);

            builder.Property(p => p.LongDescription)
                .HasColumnType("nvarchar(max)");

            // ========================
            // Pricing
            // ========================

            builder.Property(p => p.Price)
                .HasPrecision(18, 2)
                .HasDefaultValue(0);

            builder.Property(p => p.CompareAtPrice)
                .HasPrecision(18, 2)
                .HasDefaultValue(0);

            builder.Property(p => p.CostPerUnit)
                .HasPrecision(18, 2)
                .HasDefaultValue(0);

            builder.Property(p => p.DiscountPercentage)
                .HasPrecision(5, 2)
                .HasDefaultValue(0);

            builder.Property(p => p.DiscountStartDate)
                .HasColumnType("datetime2");

            builder.Property(p => p.DiscountEndDate)
                .HasColumnType("datetime2");

            // ========================
            // Flags
            // ========================

            builder.Property(p => p.IsActive)
                .HasDefaultValue(true);

            builder.Property(p => p.IsPublished)
                .HasDefaultValue(false);

            builder.Property(p => p.IsFeatured)
                .HasDefaultValue(false);

            builder.Property(p => p.IsDigital)
                .HasDefaultValue(false);

            builder.Property(p => p.IsDeleted)
                .HasDefaultValue(false);

            builder.Property(p => p.AllowPreOrder)
                .HasDefaultValue(false);
            builder.Property(p => p.AllowBackOrder)
                .HasDefaultValue(false);

            // ========================
            // SEO
            // ========================

            builder.Property(p => p.MetaTitle)
                .HasMaxLength(100);

            builder.Property(p => p.MetaDescription)
                .HasMaxLength(300);

            builder.Property(p => p.MetaKeywords)
                .HasMaxLength(200);

            // ========================
            // Audit
            // ========================

            builder.Property(p => p.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(p => p.UpdatedAt);

            builder.Property(p => p.CreatedBy)
                .HasMaxLength(100);

            builder.Property(p => p.UpdatedBy)
                .HasMaxLength(100);

            builder.Property(p => p.DeletedAt);

            // ========================
            // Indexes
            // ========================

            builder.HasIndex(p => p.Name);

            builder.HasIndex(p => p.Price);

            builder.HasIndex(p => new { p.IsPublished, p.IsActive });

            builder.HasIndex(p => p.CreatedAt);

            // ãåã ÌÏðÇ ááÃÏÇÁ Ýí ÇáÓæÝÊ ÏíáíÊ
            builder.HasIndex(p => p.IsDeleted);

            // ========================
            // Relationships
            // ========================

            builder.HasOne(p => p.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(p => p.Images)
                .WithOne(i => i.Product)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Variants)
                .WithOne(v => v.Product)
                .HasForeignKey(v => v.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Features)
               .WithOne(pf => pf.Product)
               .HasForeignKey(pf => pf.ProductId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Tags)
                .WithOne(t => t.Product)
                .HasForeignKey(t => t.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Inventories)
                .WithOne(i => i.Product)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.ProductSuppliers)
                .WithOne(ps => ps.Product)
                .HasForeignKey(ps => ps.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // ========================
            // ?? ÇáäÇÞÕ ÚäÏß
            // Ratings
            // ========================

            builder.HasMany(p => p.Ratings)
                .WithOne(r => r.Product)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // ========================
            // Optional Enhancements (ãåãíä)
            // ========================

            // ãäÚ Þíã ÓÇáÈÉ
            builder.HasCheckConstraint("CK_Product_Price", "[Price] >= 0");
            builder.HasCheckConstraint("CK_Product_Discount", "[DiscountPercentage] BETWEEN 0 AND 100");

            // ÊÍÓíä ÇáÈÍË
            builder.HasIndex(p => new { p.Name, p.IsPublished });

            // ÝáÊÑ ááÜ Soft Delete
            builder.HasQueryFilter(p => !p.IsDeleted);
        }
    }
}