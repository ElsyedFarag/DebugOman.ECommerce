using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
    {
        public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
        {
            builder.ToTable("PaymentTransactions");

            builder.HasKey(pt => pt.Id);

            // ÇáÚáÇÞÉ ãÚ Payment
            builder.HasOne(pt => pt.Payment)
                .WithMany(p => p.Transactions)
                .HasForeignKey(pt => pt.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            // ÇáÎÕÇÆÕ
            builder.Property(pt => pt.TransactionType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(pt => pt.GatewayTransactionId)
                .HasMaxLength(500);

            builder.Property(pt => pt.GatewayResponse)
                .HasMaxLength(500);

            builder.Property(pt => pt.Amount)
                .HasColumnType("decimal(18,2)");

            builder.Property(pt => pt.Status)
                .HasMaxLength(50);

            builder.Property(pt => pt.ErrorMessage)
                .HasMaxLength(500);

            builder.Property(pt => pt.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(pt => pt.IpAddress)
                .HasMaxLength(100);

            builder.Property(pt => pt.UserAgent)
                .HasMaxLength(500);

            // Indexes (ÇÎÊíÇÑí áßä ãÝíÏ ááÃÏÇÁ)
            builder.HasIndex(pt => pt.PaymentId);
            builder.HasIndex(pt => pt.TransactionType);
            builder.HasIndex(pt => pt.CreatedAt);
        }
    }

}