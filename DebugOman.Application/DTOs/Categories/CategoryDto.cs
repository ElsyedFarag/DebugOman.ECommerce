namespace DebugOman.Application.DTOs.Categories
{
    public class CategoryDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }

        public string? Description { get; set; }

        // أيقونة اختيارية (Heroicons name أو class أو URL)
        public string? Icon { get; set; }

        // لون أو Gradient (CSS class أو linear-gradient)
        public string? Color { get; set; }

        // عدد المنتجات داخل التصنيف
        public int ProductsCount { get; set; }

        // لو عندك شجرة تصنيفات
        public int? ParentCategoryId { get; set; }
    }
}
