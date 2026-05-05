using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Categories
{
    public class CategoryBaseViewModel
    {
        [Required(ErrorMessage = "Category name is required")]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Icon { get; set; }

        [MaxLength(200)]
        public string? Color { get; set; }
        [Required]
        [MaxLength(150)]
        [RegularExpression(@"^[a-z0-9-]+$")]
        public string Slug { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public int? ParentCategoryId { get; set; }
    }
}