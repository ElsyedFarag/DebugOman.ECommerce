using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DebugOman.Domain.Entities;

namespace DebugOman.Infrastructure.Configurations
{
    public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
    {
        public void Configure(EntityTypeBuilder<SystemSetting> builder)
        {
            builder.ToTable("SystemSettings");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.Key)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(s => s.Key)
                .IsUnique();

            builder.Property(s => s.Value)
                .IsRequired()
                .HasMaxLength(4000); // Support longer values for JSON

            builder.Property(s => s.Description)
                .HasMaxLength(500)
                .IsRequired(false);

            builder.Property(s => s.Category)
                .HasMaxLength(50)
                .IsRequired(false)
                .HasDefaultValue("General");

            builder.Property(s => s.GroupName)
                .HasMaxLength(100)
                .IsRequired(false);

            builder.Property(s => s.DataType)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("string");

            builder.Property(s => s.DisplayOrder)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(s => s.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(s => s.IsEncrypted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(s => s.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(s => s.UpdatedAt)
                .IsRequired(false);

            builder.Property(s => s.UpdatedBy)
                .HasMaxLength(100)
                .IsRequired(false);

            // Indexes for better performance
            builder.HasIndex(s => s.Category)
                .HasDatabaseName("IX_SystemSettings_Category");

            builder.HasIndex(s => s.GroupName)
                .HasDatabaseName("IX_SystemSettings_GroupName");

            builder.HasIndex(s => new { s.IsActive, s.Category })
                .HasDatabaseName("IX_SystemSettings_Active_Category");

            builder.HasIndex(s => s.DisplayOrder)
                .HasDatabaseName("IX_SystemSettings_DisplayOrder");
        }
    }

    public class SystemSettingGroupConfiguration : IEntityTypeConfiguration<SystemSettingGroup>
    {
        public void Configure(EntityTypeBuilder<SystemSettingGroup> builder)
        {
            builder.ToTable("SystemSettingGroups");

            builder.HasKey(g => g.Id);

            builder.Property(g => g.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(g => g.Name)
                .IsUnique();

            builder.Property(g => g.Description)
                .HasMaxLength(200)
                .IsRequired(false);

            builder.Property(g => g.Icon)
                .HasMaxLength(50)
                .IsRequired(false)
                .HasDefaultValue("bi-gear");

            builder.Property(g => g.DisplayOrder)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(g => g.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            // Indexes
            builder.HasIndex(g => g.DisplayOrder)
                .HasDatabaseName("IX_SystemSettingGroups_DisplayOrder");

            builder.HasIndex(g => g.IsActive)
                .HasDatabaseName("IX_SystemSettingGroups_IsActive");

            // Relationship with SystemSetting
            builder.HasMany(g => g.Settings)
                .WithOne()
                .HasForeignKey(s => s.GroupName)
                .HasPrincipalKey(g => g.Name)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}