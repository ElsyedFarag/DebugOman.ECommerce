namespace DebugOman.Application.ViewModels.Brands
{
    public class BrandsManagementViewModel
    {
        public IEnumerable<BrandListItemViewModel> Brands { get; set; }
            = new List<BrandListItemViewModel>();

        // Stats
        public int TotalBrands { get; set; }
        public int ActiveBrands { get; set; }
        public int FeaturedBrands { get; set; }
        public int TotalProducts { get; set; }

        // Filters
        public string? SearchTerm { get; set; }
        public string? StatusFilter { get; set; }
        public string? FeaturedFilter { get; set; }

        public bool HasBrands => Brands.Any();
    }
}