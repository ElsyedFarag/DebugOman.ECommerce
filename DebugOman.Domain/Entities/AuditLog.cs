using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class AuditLog
    {
        [Key]
        public long Id { get; set; }

        [Required, MaxLength(50)]
        public string? UserId { get; set; }

        [MaxLength(256)]
        public string? UserName { get; set; }

        [Required, MaxLength(100)]
        public string? Action { get; set; }

        [Required, MaxLength(100)]
        public string? Entity { get; set; }

        public string? EntityId { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public string? OldValues { get; set; } // JSON

        public string? NewValues { get; set; } // JSON

        [MaxLength(50)]
        public string? IpAddress { get; set; }

        [MaxLength(50)]
        public string? UserAgent { get; set; }

        [MaxLength(20)]
        public string? ActionType { get; set; } // Create, Update, Delete, Login, Logout, View

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Additional properties for filtering
        [MaxLength(50)]
        public string? Controller { get; set; }

        [MaxLength(50)]
        public string? ActionMethod { get; set; }

        public bool IsSuccess { get; set; } = true;

        [MaxLength(int.MaxValue)]
        public string? ErrorMessage { get; set; }
    }

    public enum AuditActionType
    {
        Create,
        Update,
        Delete,
        View,
        Login,
        Logout,
        Export,
        Import,
        Approve,
        Reject,
        Pay,
        Generate
    }
}