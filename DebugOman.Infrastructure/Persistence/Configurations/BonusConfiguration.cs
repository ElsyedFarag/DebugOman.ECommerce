using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class BonusConfiguration : IEntityTypeConfiguration<Bonus>
    {
        public void Configure(EntityTypeBuilder<Bonus> builder)
        {
            builder.ToTable("Bonuses");

            // =====================
            // KEY
            // =====================
            builder.HasKey(b => b.Id);

            // =====================
            // PROPERTIES
            // =====================
            builder.Property(b => b.Type)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(b => b.Title)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(b => b.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(b => b.Reason)
                .HasMaxLength(500);

            builder.Property(b => b.ApprovedBy)
                .HasMaxLength(200);

            // =====================
            // INDEXES
            // =====================
            builder.HasIndex(b => b.EmployeeId);
            builder.HasIndex(b => b.Type);
            builder.HasIndex(b => b.IsPaid);
            builder.HasIndex(b => b.BonusDate);

            // =====================
            // RELATIONSHIPS
            // =====================
            builder.HasOne(b => b.Employee)
                .WithMany(e => e.Bonuses)
                .HasForeignKey(b => b.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================
            // DEFAULT VALUES
            // =====================
            builder.Property(b => b.IsPaid)
                .HasDefaultValue(false);

            builder.Property(b => b.BonusDate)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(b => b.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
}