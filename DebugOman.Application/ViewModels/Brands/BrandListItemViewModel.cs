namespace DebugOman.Application.ViewModels.Brands
{
    public class BrandListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;

        public string? Logo { get; set; }
        public string? Description { get; set; }
        public string? ShortDescription { get; set; }

        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
        public bool IsFeatured { get; set; }

        public int ViewCount { get; set; }
        public int ProductsCount { get; set; }

        public DateTime CreatedAt { get; set; }

        // optional SEO / contact (for grid display)
        public string? Website { get; set; }
        public string? Email { get; set; }
    }
}