namespace DebugOman.Application.ViewModels.Employees
{
    public class EmployeeIndexViewModel
    {
        // Statistics Properties
        public int TotalEmployees { get; set; }
        public int ActiveCount { get; set; }
        public int VerifiedCount { get; set; }
        public int InactiveCount => TotalEmployees - ActiveCount;

        // Filter Properties
        public string SearchTerm { get; set; } = string.Empty;
        public string StatusFilter { get; set; } = "all";

        // Pagination Properties
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; } = 10;

        // Employee List
        public List<EmployeeListItemViewModel> Employees { get; set; } = new();
    }
}