using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Brands
{
    public class CreateBrandViewModel
    {
        [Required]
        [StringLength(200, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
        public string Slug { get; set; } = string.Empty;

        [StringLength(300)]
        public string? ShortDescription { get; set; }

        public string? Description { get; set; }

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; } = false;

        // SEO
        [StringLength(160)]
        public string? MetaTitle { get; set; }

        [StringLength(320)]
        public string? MetaDescription { get; set; }

        [StringLength(500)]
        public string? MetaKeywords { get; set; }

        [Url]
        public string? CanonicalUrl { get; set; }

        // Contact
        [Url]
        public string? Website { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        [Phone]
        public string? Phone { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        // Files
        public IFormFile? LogoFile { get; set; }
        public IFormFile? BannerFile { get; set; }
        
        public string? Logo { get; set; }
        public string? Banner { get; set; }

        // system fields
        public string? CreatedBy { get; set; }
    }
}