using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class HeroSlideConfiguration : IEntityTypeConfiguration<HeroSlide>
    {
        public void Configure(EntityTypeBuilder<HeroSlide> builder)
        {
            // Table Name
            builder.ToTable("HeroSlides");

            // Primary Key
            builder.HasKey(x => x.Id);

            // Properties
            builder.Property(x => x.Title)
                   .IsRequired()
                   .HasMaxLength(200);

            builder.Property(x => x.Subtitle)
                   .HasMaxLength(300);

            builder.Property(x => x.Description)
                   .HasMaxLength(1000);

            builder.Property(x => x.ImageUrl)
                   .IsRequired();

            builder.Property(x => x.CtaText)
                   .HasMaxLength(100);

            builder.Property(x => x.CtaLink);

            builder.Property(x => x.Gradient);

            builder.Property(x => x.IsActive)
                   .HasDefaultValue(true);

            builder.Property(x => x.Order)
                   .IsRequired();

            // Index (ãåã ááÊÑÊíÈ)
            builder.HasIndex(x => x.Order);
        }
    }
}