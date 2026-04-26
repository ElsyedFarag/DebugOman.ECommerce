using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Brands
{
    public class EditBrandViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required, StringLength(200, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
        public string Slug { get; set; } = string.Empty;

        [StringLength(300)]
        public string? ShortDescription { get; set; }

        public string? Description { get; set; }

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; }
        public bool IsFeatured { get; set; }

        // SEO
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public string? CanonicalUrl { get; set; }

        // Contact
        public string? Website { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }

        // Current images
        public string? Logo { get; set; }
        public string? BannerImage { get; set; }

        // New uploads
        public IFormFile? LogoFile { get; set; }
        public IFormFile? BannerFile { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }

        public int ViewCount { get; set; }
    }
}