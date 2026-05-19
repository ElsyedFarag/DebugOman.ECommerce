using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class BannerConfiguration : IEntityTypeConfiguration<Banner>
    {
        public void Configure(EntityTypeBuilder<Banner> builder)
        {
            builder.ToTable("Banners");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.Subtitle)
                .HasMaxLength(300);

            builder.Property(x => x.Description)
                .HasMaxLength(1000);

            builder.Property(x => x.ImageUrl)
                .IsRequired();

            builder.Property(x => x.ButtonText)
                .HasMaxLength(100);

            builder.Property(x => x.ButtonLink)
                .HasMaxLength(500);

            builder.Property(x => x.Gradient)
                .HasMaxLength(200);
        }
    }
}