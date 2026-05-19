using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DebugOman.Infrastructure.Persistence.Configurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            // Primary Key
            builder.HasKey(al => al.Id);

            // Properties
            builder.Property(al => al.UserId)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(al => al.UserName)
                .HasMaxLength(256);

            builder.Property(al => al.Action)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(al => al.Entity)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(al => al.EntityId)
                .HasMaxLength(100);

            builder.Property(al => al.Description)
                .HasMaxLength(500);

            builder.Property(al => al.OldValues)
                .HasColumnType("nvarchar(max)");

            builder.Property(al => al.NewValues)
                .HasColumnType("nvarchar(max)");

            builder.Property(al => al.IpAddress)
                .HasMaxLength(50);

            builder.Property(al => al.UserAgent)
                .HasMaxLength(500);

            builder.Property(al => al.ActionType)
                .HasMaxLength(20);

            builder.Property(al => al.Controller)
                .HasMaxLength(50);

            builder.Property(al => al.ActionMethod)
                .HasMaxLength(50);

            builder.Property(al => al.ErrorMessage)
                .HasMaxLength(int.MaxValue);

            // CreatedAt with default value
            builder.Property(al => al.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            // IsSuccess default value
            builder.Property(al => al.IsSuccess)
                .IsRequired()
                .HasDefaultValue(true);

            // Indexes for better performance
            builder.HasIndex(al => al.CreatedAt)
                .HasDatabaseName("IX_AuditLogs_CreatedAt");

            builder.HasIndex(al => al.UserId)
                .HasDatabaseName("IX_AuditLogs_UserId");

            builder.HasIndex(al => al.Action)
                .HasDatabaseName("IX_AuditLogs_Action");

            builder.HasIndex(al => al.Entity)
                .HasDatabaseName("IX_AuditLogs_Entity");

            builder.HasIndex(al => new { al.Entity, al.EntityId })
                .HasDatabaseName("IX_AuditLogs_Entity_EntityId");

            builder.HasIndex(al => al.ActionType)
                .HasDatabaseName("IX_AuditLogs_ActionType");

            // Composite index for common queries
            builder.HasIndex(al => new { al.CreatedAt, al.Action })
                .HasDatabaseName("IX_AuditLogs_CreatedAt_Action");

            builder.HasIndex(al => new { al.Entity, al.CreatedAt })
                .HasDatabaseName("IX_AuditLogs_Entity_CreatedAt");
        }
    }
}