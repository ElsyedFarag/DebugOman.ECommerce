using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Categories
{
    public class CategoryDetailsViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Color { get; set; }
        public string? Description { get; set; }

        public int? ParentCategoryId { get; set; }
        public string? ParentCategoryName { get; set; }

        public int SubCategoriesCount { get; set; }
        public int ProductsCount { get; set; }

        public List<SubCategoryViewModel> SubCategories { get; set; }
            = new();
    }
}