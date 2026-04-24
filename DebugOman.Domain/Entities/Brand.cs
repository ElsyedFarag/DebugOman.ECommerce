using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class Brand
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Brand name is required")]
        [MaxLength(150, ErrorMessage = "Brand name cannot exceed 150 characters")]
        [Display(Name = "Brand Name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Slug is required")]
        [MaxLength(150, ErrorMessage = "Slug cannot exceed 150 characters")]
        [RegularExpression(@"^[a-z0-9-]+$", ErrorMessage = "Slug can only contain lowercase letters, numbers, and hyphens")]
        [Display(Name = "Slug")]
        public string Slug { get; set; }

        [MaxLength(500, ErrorMessage = "Logo path cannot exceed 500 characters")]
        [Display(Name = "Logo")]
        public string Logo { get; set; }

        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        [Display(Name = "Description")]
        [DataType(DataType.MultilineText)]
        public string Description { get; set; }

        // SEO Fields
        [MaxLength(160, ErrorMessage = "Meta title cannot exceed 160 characters")]
        [Display(Name = "Meta Title")]
        public string MetaTitle { get; set; }

        [MaxLength(320, ErrorMessage = "Meta description cannot exceed 320 characters")]
        [Display(Name = "Meta Description")]
        [DataType(DataType.MultilineText)]
        public string MetaDescription { get; set; }

        [MaxLength(150, ErrorMessage = "Meta keywords cannot exceed 150 characters")]
        [Display(Name = "Meta Keywords")]
        public string MetaKeywords { get; set; }

        // Status Fields
        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Is Featured")]
        public bool IsFeatured { get; set; } = false;

        // Display Order
        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; } = 0;

        // SEO Friendly URL
        [MaxLength(255)]
        [Display(Name = "Canonical URL")]
        public string CanonicalUrl { get; set; }

        // Timestamps
        [Display(Name = "Created At")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Updated At")]
        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        [Display(Name = "Created By")]
        [MaxLength(100)]
        public string CreatedBy { get; set; }

        [Display(Name = "Updated By")]
        [MaxLength(100)]
        public string? UpdatedBy { get; set; }

        // Contact Information
        [MaxLength(255)]
        [Display(Name = "Website URL")]
        [DataType(DataType.Url)]
        public string Website { get; set; }

        [MaxLength(255)]
        [Display(Name = "Email Address")]
        [DataType(DataType.EmailAddress)]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [MaxLength(50)]
        [Display(Name = "Phone Number")]
        [Phone(ErrorMessage = "Invalid phone number")]
        public string Phone { get; set; }

        [MaxLength(500)]
        [Display(Name = "Address")]
        public string Address { get; set; }

        // Additional Fields
        [Display(Name = "View Count")]
        public int ViewCount { get; set; } = 0;

        [Display(Name = "Sort Description")]
        [MaxLength(300)]
        [DataType(DataType.MultilineText)]
        public string ShortDescription { get; set; }

        // Banner/Header Image
        [MaxLength(500)]
        [Display(Name = "Banner Image")]
        public string BannerImage { get; set; }

        // JSON Data for extra fields (flexible)
        [Display(Name = "Additional Data")]
        [Column(TypeName = "nvarchar(max)")]
        public string AdditionalData { get; set; } // Store JSON

        // Navigation Properties
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}