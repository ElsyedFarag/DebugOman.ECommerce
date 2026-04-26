namespace DebugOman.Application.ViewModels.Categories
{
    public class EditCategoryViewModel : CategoryBaseViewModel
    {
        public int Id { get; set; }

        public int SubCategoriesCount { get; set; }
        public int ProductsCount { get; set; }
    }
}