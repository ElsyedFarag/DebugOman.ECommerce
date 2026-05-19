using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.LastName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.Email)
                .HasMaxLength(200)
                .IsRequired(false);

            builder.HasIndex(c => c.Email)
                .IsUnique()
                .HasFilter("[Email] IS NOT NULL");

            builder.Property(c => c.PhoneNumber)
                .HasMaxLength(50)
                .IsRequired(false);

            builder.HasIndex(c => c.PhoneNumber)
                .IsUnique()
                .HasFilter("[PhoneNumber] IS NOT NULL");

            builder.Property(c => c.Address)
                .HasMaxLength(500)
                .IsRequired(false);

            builder.Property(c => c.City)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(c => c.State)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(c => c.ZipCode)
                .HasMaxLength(20)
                .IsRequired(false);

            builder.Property(c => c.Country)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(c => c.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(c => c.IsVerified)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(c => c.JoinDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(c => c.TotalOrders)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(c => c.TotalSpent)
                .IsRequired()
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0);

            builder.Property(c => c.Notes)
                .HasMaxLength(1000)
                .IsRequired(false);

            builder.Property(c => c.DateOfBirth)
                .HasColumnType("date")
                .IsRequired(false);

            builder.Property(c => c.Gender)
                .HasMaxLength(20)
                .IsRequired(false);

            builder.Property(c => c.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(c => c.DeletedAt)
                .IsRequired(false);

            builder.Property(c => c.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(c => c.UpdatedAt)
                .IsRequired(false);

            builder.Property(c => c.CreatedBy)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(c => c.UpdatedBy)
                .HasMaxLength(100)
                .IsRequired(false);

            // Relationships
            builder.HasOne(c => c.IdentityUser)
                .WithMany()
                .HasForeignKey(c => c.IdentityUserId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(c => c.Addresses)
                .WithOne(a => a.Customer)
                .HasForeignKey(a => a.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Orders)
                .WithOne(o => o.Customer)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Query filter for soft delete
            builder.HasQueryFilter(c => !c.IsDeleted);
        }
    }
}