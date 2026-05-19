using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> builder)
        {
          
            builder.HasKey(s => s.Id);
            
            builder.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.HasIndex(s => s.Name);

            builder.Property(s => s.Email)
                .HasMaxLength(200);

            builder.Property(s => s.Phone)
                .HasMaxLength(50);
            builder.Property(s => s.Address)
                .HasMaxLength(100);

            builder.Property(s => s.Rating)
                .HasPrecision(3, 2)  
                .HasDefaultValue(0);

            builder.Property(s => s.DelayCount)
                .HasDefaultValue(0);
            
            builder.Property(s => s.IsActive)
                .HasDefaultValue(true);

            builder.Property(s => s.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasMany(s => s.ProductSuppliers)
                .WithOne(ps => ps.Supplier)
                .HasForeignKey(ps => ps.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(s => s.IsActive);
            builder.HasIndex(s => s.Rating);
        }
    }
}
