using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Employees
{
    public class EmployeeListItemViewModel
    {
        public int Id { get; set; }
        public string? EmployeeCode { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";

        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Department { get; set; }
        public string? Position { get; set; }
        public decimal BaseSalary { get; set; }
        public bool IsActive { get; set; }
        public bool IsVerified { get; set; }

        public string Initials =>
            (FirstName?.FirstOrDefault() ?? '?').ToString() +
            (LastName?.FirstOrDefault() ?? '?').ToString();

        public string FormattedSalary => BaseSalary.ToString("C");
        public string StatusBadgeColor => IsActive ? "success" : "danger";
        public string StatusIcon => IsActive ? "check-circle" : "x-circle";
        public string VerifiedBadgeColor => IsVerified ? "success" : "warning";
        public string VerifiedIcon => IsVerified ? "patch-check" : "clock";
    }
}