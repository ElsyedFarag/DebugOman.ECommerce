using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.HeroSlides
{
    public class HeroSlideViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        [Display(Name = "Title")]
        public string Title { get; set; }

        [StringLength(500, ErrorMessage = "Subtitle cannot exceed 500 characters")]
        [Display(Name = "Subtitle")]
        public string Subtitle { get; set; }

        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [StringLength(1000, ErrorMessage = "Image URL cannot exceed 1000 characters")]
        [Display(Name = "Image URL")]
        public string? ImageUrl { get; set; }

        [StringLength(100, ErrorMessage = "CTA text cannot exceed 100 characters")]
        [Display(Name = "CTA Button Text")]
        public string CtaText { get; set; }

        [StringLength(500, ErrorMessage = "CTA link cannot exceed 500 characters")]
        [Display(Name = "CTA Link")]
        public string CtaLink { get; set; }

        [StringLength(500, ErrorMessage = "Gradient cannot exceed 500 characters")]
        [Display(Name = "Background Gradient")]
        public string Gradient { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Range(0, 100, ErrorMessage = "Order must be between 0 and 100")]
        [Display(Name = "Display Order")]
        public int Order { get; set; }

        [Display(Name = "Image File")]
        public IFormFile? ImageFile { get; set; }
    }
}