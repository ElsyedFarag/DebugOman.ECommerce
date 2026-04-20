using DebugOman.Domain.Entities;

namespace DebugOman.Application.ViewModels.Products
{
    public class ProductListViewModel
    {
        public IEnumerable<Product> Products { get; set; } = new List<Product>();
        public Dictionary<int, Inventory> ProductInventories { get; set; } = new Dictionary<int, Inventory>();

        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }

        public string SearchTerm { get; set; } = string.Empty;
        public string CurrentSort { get; set; } = "newest";
    }
}
