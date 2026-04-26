using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Configurations
{
    public class QuotationHistoryConfiguration : IEntityTypeConfiguration<QuotationHistory>
    {
        public void Configure(EntityTypeBuilder<QuotationHistory> builder)
        {
            builder.ToTable("QuotationHistories");

            // =====================
            // KEY
            // =====================
            builder.HasKey(qh => qh.Id);

            // ==========================================
            // Identity Column for QuotationHistory
            // ==========================================
            builder.Property(qh => qh.Id)
                .UseIdentityColumn()
                .ValueGeneratedOnAdd();

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(qh => qh.QuotationId);
            builder.HasIndex(qh => qh.PreviousStatus);
            builder.HasIndex(qh => qh.NewStatus);
            builder.HasIndex(qh => qh.ChangedAt);
            builder.HasIndex(qh => qh.ChangedBy);

            // =====================
            // FOREIGN KEYS
            // =====================
            builder.Property(qh => qh.QuotationId)
                .IsRequired();

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(qh => qh.Quotation)
                .WithMany(q => q.Histories)
                .HasForeignKey(qh => qh.QuotationId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================
            // STATUS FIELDS - Convert enums to int
            // =====================
            builder.Property(qh => qh.PreviousStatus)
                .IsRequired()
                .HasConversion<int>();

            builder.Property(qh => qh.NewStatus)
                .IsRequired()
                .HasConversion<int>();

            // =====================
            // CHANGE NOTE
            // =====================
            builder.Property(qh => qh.ChangeNote)
                .HasMaxLength(500);

            // =====================
            // AUDIT FIELDS
            // =====================
            builder.Property(qh => qh.ChangedBy)
                .HasMaxLength(100);

            builder.Property(qh => qh.ChangedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("GETUTCDATE()");

            // =====================
            // ADDITIONAL INFO
            // =====================
            builder.Property(qh => qh.IpAddress)
                .HasMaxLength(50);

            builder.Property(qh => qh.UserAgent)
                .HasMaxLength(500);
        }
    }
}