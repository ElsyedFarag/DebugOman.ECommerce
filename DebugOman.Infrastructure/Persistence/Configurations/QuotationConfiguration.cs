using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
    {
        public void Configure(EntityTypeBuilder<Quotation> builder)
        {
            builder.ToTable("Quotations");

            builder.HasKey(q => q.Id);

            builder.Property(q => q.QuotationNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(q => q.QuotationNumber)
                .IsUnique();

            builder.Property(q => q.Status)
                 .HasConversion<string>()
                 .HasMaxLength(50);

            // العلاقات
            builder.HasOne(q => q.Customer)
                .WithMany()
                .HasForeignKey(q => q.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(q => q.Order)
                .WithMany()
                .HasForeignKey(q => q.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(q => q.Invoice)
                .WithMany()
                .HasForeignKey(q => q.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(q => q.CreatedByEmployee)
                .WithMany()
                .HasForeignKey(q => q.CreatedByEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(q => q.RejectedByEmployee)
                .WithMany()
                .HasForeignKey(q => q.RejectedByEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // القيم المالية
            builder.Property(q => q.SubTotal)
                .HasColumnType("decimal(18,2)");

            builder.Property(q => q.Discount)
                .HasColumnType("decimal(18,2)");

            builder.Property(q => q.Tax)
                .HasColumnType("decimal(18,2)");

            builder.Property(q => q.ShippingCost)
                .HasColumnType("decimal(18,2)");

            builder.Property(q => q.TotalAmount)
                .HasColumnType("decimal(18,2)");

            builder.Property(q => q.SpecialDiscountPercentage)
                .HasColumnType("decimal(5,2)");

            // الفهارس
            builder.HasIndex(q => q.CustomerId);
            builder.HasIndex(q => q.OrderId);
            builder.HasIndex(q => q.InvoiceId);
            builder.HasIndex(q => q.CreatedByEmployeeId);
            builder.HasIndex(q => q.Status);
            builder.HasIndex(q => q.QuotationDate);
            builder.HasIndex(q => q.ValidUntil);
            builder.HasIndex(q => q.IsArchived);
            builder.HasIndex(q => q.CreatedAt);

            // تصفية تلقائية للعناصر غير المؤرشفة
            builder.HasQueryFilter(q => !q.IsArchived);
        }
    }

    public class QuotationItemConfiguration : IEntityTypeConfiguration<QuotationItem>
    {
        public void Configure(EntityTypeBuilder<QuotationItem> builder)
        {
            builder.ToTable("QuotationItems");

            builder.HasKey(qi => qi.Id);

            builder.Property(qi => qi.Quantity)
                .IsRequired();

            builder.Property(qi => qi.UnitPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(qi => qi.TotalPrice)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(qi => qi.SpecialPrice)
                .HasColumnType("decimal(18,2)");

            builder.Property(qi => qi.LineDiscountPercentage)
                .HasColumnType("decimal(5,2)");

            builder.Property(qi => qi.LineDiscountAmount)
                .HasColumnType("decimal(18,2)");

            builder.Property(qi => qi.EstimatedCostPerUnit)
                .HasColumnType("decimal(18,2)");

            // العلاقات
            builder.HasOne(qi => qi.Quotation)
                .WithMany(q => q.QuotationItems)
                .HasForeignKey(qi => qi.QuotationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(qi => qi.Product)
                .WithMany()
                .HasForeignKey(qi => qi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // الفهارس
            builder.HasIndex(qi => qi.QuotationId);
            builder.HasIndex(qi => qi.ProductId);
            builder.HasIndex(qi => qi.IsManualProduct);

            // القيود
            builder.ToTable(t => t.HasCheckConstraint("CK_QuotationItem_Quantity", "[Quantity] > 0"));
            builder.ToTable(t => t.HasCheckConstraint("CK_QuotationItem_UnitPrice", "[UnitPrice] >= 0"));
        }
    }

    public class QuotationHistoryConfiguration : IEntityTypeConfiguration<QuotationHistory>
    {
        public void Configure(EntityTypeBuilder<QuotationHistory> builder)
        {
            builder.ToTable("QuotationHistory");

            builder.HasKey(qh => qh.Id);

            builder.Property(qh => qh.ChangeReason)
                .HasMaxLength(500);

            builder.Property(qh => qh.Notes)
                .HasMaxLength(1000);

            builder.Property(qh => qh.IpAddress)
                .HasMaxLength(50);

            builder.Property(q => q.OldStatus)
                 .HasConversion<string>()
                 .HasMaxLength(50);

            builder.Property(q => q.NewStatus)
                 .HasConversion<string>()
                 .HasMaxLength(50);

            // العلاقات
            builder.HasOne(qh => qh.Quotation)
                .WithMany(q => q.History)
                .HasForeignKey(qh => qh.QuotationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(qh => qh.ChangedByEmployee)
                .WithMany()
                .HasForeignKey(qh => qh.ChangedByEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // الفهارس
            builder.HasIndex(qh => qh.QuotationId);
            builder.HasIndex(qh => qh.ChangedByEmployeeId);
            builder.HasIndex(qh => qh.ChangedAt);
            builder.HasIndex(qh => new { qh.QuotationId, qh.ChangedAt });
        }
    }

    public class QuotationTemplateConfiguration : IEntityTypeConfiguration<QuotationTemplate>
    {
        public void Configure(EntityTypeBuilder<QuotationTemplate> builder)
        {
            builder.ToTable("QuotationTemplates");

            builder.HasKey(qt => qt.Id);

            builder.Property(qt => qt.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(qt => qt.Description)
                .HasMaxLength(500);

            builder.Property(qt => qt.DefaultDiscountPercentage)
                .HasColumnType("decimal(5,2)");

            builder.Property(qt => qt.DefaultTermsAndConditions)
                .HasMaxLength(1000);

            // العلاقات
            builder.HasOne(qt => qt.CreatedByEmployee)
                .WithMany()
                .HasForeignKey(qt => qt.CreatedByEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // الفهارس
            builder.HasIndex(qt => qt.Name);
            builder.HasIndex(qt => qt.IsActive);
            builder.HasIndex(qt => qt.CreatedAt);
        }
    }

    public class QuotationTemplateItemConfiguration : IEntityTypeConfiguration<QuotationTemplateItem>
    {
        public void Configure(EntityTypeBuilder<QuotationTemplateItem> builder)
        {
            builder.ToTable("QuotationTemplateItems");

            builder.HasKey(qti => qti.Id);

            builder.Property(qti => qti.ManualProductName)
                .HasMaxLength(200);

            builder.Property(qti => qti.ManualProductSku)
                .HasMaxLength(100);

            builder.Property(qti => qti.ManualProductDescription)
                .HasMaxLength(500);

            builder.Property(qti => qti.UnitPrice)
                .HasColumnType("decimal(18,2)");

            builder.Property(qti => qti.LineDiscountPercentage)
                .HasColumnType("decimal(5,2)");

            builder.Property(qti => qti.Notes)
                .HasMaxLength(500);

            // العلاقات
            builder.HasOne(qti => qti.Template)
                .WithMany(qt => qt.TemplateItems)
                .HasForeignKey(qti => qti.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(qti => qti.Product)
                .WithMany()
                .HasForeignKey(qti => qti.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // الفهارس
            builder.HasIndex(qti => qti.TemplateId);
            builder.HasIndex(qti => qti.ProductId);
            builder.HasIndex(qti => new { qti.TemplateId, qti.SortOrder });
        }
    }
}