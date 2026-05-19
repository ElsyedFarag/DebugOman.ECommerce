using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            // Primary Key
            builder.HasKey(n => n.Id);

            // Title
            builder.Property(n => n.Title)
                .IsRequired()
                .HasMaxLength(200)
                .HasColumnName("Title")
                .HasColumnType("nvarchar(200)");

            // Message
            builder.Property(n => n.Message)
                .IsRequired()
                .HasMaxLength(1000)
                .HasColumnName("Message")
                .HasColumnType("nvarchar(1000)");

            // Type (Enum)
            builder.Property(n => n.Type)
                .IsRequired()
                .HasColumnName("Type")
                .HasConversion<int>();

            // Icon
            builder.Property(n => n.Icon)
                .HasMaxLength(255)
                .HasColumnName("Icon")
                .HasColumnType("nvarchar(255)");

            // Link
            builder.Property(n => n.Link)
                .HasMaxLength(500)
                .HasColumnName("Link")
                .HasColumnType("nvarchar(500)");

            // IsRead
            builder.Property(n => n.IsRead)
                .IsRequired()
                .HasDefaultValue(false)
                .HasColumnName("IsRead");

            // UserId
            builder.Property(n => n.UserId)
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnName("UserId")
                .HasColumnType("nvarchar(100)");

            // CreatedAt
            builder.Property(n => n.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()")
                .HasColumnName("CreatedAt");

            // ReadAt
            builder.Property(n => n.ReadAt)
                .HasColumnName("ReadAt");

            // Indexes
            builder.HasIndex(n => n.UserId)
                .HasDatabaseName("IX_Notifications_UserId");

            builder.HasIndex(n => n.IsRead)
                .HasDatabaseName("IX_Notifications_IsRead");

            builder.HasIndex(n => n.CreatedAt)
                .HasDatabaseName("IX_Notifications_CreatedAt");

            builder.HasIndex(n => new { n.UserId, n.IsRead })
                .HasDatabaseName("IX_Notifications_UserId_IsRead");

            builder.HasIndex(n => n.Type)
                .HasDatabaseName("IX_Notifications_Type");
        }
    }
}