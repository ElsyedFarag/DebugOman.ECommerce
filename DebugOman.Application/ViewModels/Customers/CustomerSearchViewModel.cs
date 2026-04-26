using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerSearchViewModel
    {
        [Display(Name = "Search Term")]
        public string? SearchTerm { get; set; }

        [Display(Name = "Status")]
        public string? StatusFilter { get; set; }

        [Display(Name = "Verification")]
        public string? VerifiedFilter { get; set; }

        [Display(Name = "Date From")]
        [DataType(DataType.Date)]
        public DateTime? DateFrom { get; set; }

        [Display(Name = "Date To")]
        [DataType(DataType.Date)]
        public DateTime? DateTo { get; set; }

        [Display(Name = "Min Total Spent")]
        [DataType(DataType.Currency)]
        public decimal? MinTotalSpent { get; set; }

        [Display(Name = "Max Total Spent")]
        [DataType(DataType.Currency)]
        public decimal? MaxTotalSpent { get; set; }

        [Display(Name = "Country")]
        public string? Country { get; set; }

        [Display(Name = "Sort By")]
        public string? SortBy { get; set; }

        [Display(Name = "Sort Direction")]
        public string? SortDirection { get; set; }

        // Pagination
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;

        // Available options for dropdowns
        public List<string> AvailableStatuses { get; set; } = new() { "all", "active", "inactive" };
        public List<string> AvailableVerifications { get; set; } = new() { "all", "verified", "unverified" };
        public List<string> AvailableSortFields { get; set; } = new() { "name", "joinDate", "totalSpent", "totalOrders" };
        public List<string> AvailableCountries { get; set; } = new();
    }
}