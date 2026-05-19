using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class ProductRatingConfiguration : IEntityTypeConfiguration<ProductRating>
    {
        public void Configure(EntityTypeBuilder<ProductRating> builder)
        {
            builder.HasKey(pr => pr.Id);

            builder.Property(pr => pr.Stars)
                .IsRequired();
            builder.Property(pr => pr.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(pr => pr.VerifiedPurchase)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(pr => pr.Comment)
                .HasMaxLength(1000);

            builder.Property(pr => pr.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasOne(pr => pr.Product)
              .WithMany(p => p.Ratings)
              .HasForeignKey(pr => pr.ProductId)
              .OnDelete(DeleteBehavior.Restrict); // ?? гег
        }
    }
}
