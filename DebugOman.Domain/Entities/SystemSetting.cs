using System.ComponentModel.DataAnnotations;

namespace DebugOman.Domain.Entities
{
    public class SystemSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Setting Key")]
        public string Key { get; set; }

        [Required]
        [Display(Name = "Setting Value")]
        public string Value { get; set; }

        [MaxLength(500)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [MaxLength(50)]
        [Display(Name = "Category")]
        public string Category { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Is Encrypted")]
        public bool IsEncrypted { get; set; } = false;

        [Display(Name = "Data Type")]
        [MaxLength(20)]
        public string DataType { get; set; } = "string"; // string, int, bool, decimal, json

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; } = 0;

        [Display(Name = "Group Name")]
        [MaxLength(100)]
        public string GroupName { get; set; }

        // Audit
        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }

        [MaxLength(100)]
        [Display(Name = "Updated By")]
        public string UpdatedBy { get; set; }
    }

    public class SystemSettingGroup
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(200)]
        public string Description { get; set; }

        [MaxLength(50)]
        public string Icon { get; set; }

        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public virtual ICollection<SystemSetting> Settings { get; set; } = new List<SystemSetting>();
    }
}