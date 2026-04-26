using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Categories
{

    public class CategoriesManagementViewModel
    {
        public IEnumerable<CategoryDisplayViewModel> Categories { get; set; }
            = new List<CategoryDisplayViewModel>();

        public CategoriesStatisticsViewModel Statistics { get; set; }
            = new();

        public bool HasCategories => Categories.Any();
    }
}