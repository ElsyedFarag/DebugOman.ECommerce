using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Employees
{
    public class CreateEmployeeViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [Display(Name = "First Name")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 100 characters")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required")]
        [Display(Name = "Last Name")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 100 characters")]
        public string LastName { get; set; } = string.Empty;

        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Phone Number")]
        [Phone(ErrorMessage = "Invalid phone number")]
        [RegularExpression(@"^[\+]?[0-9]{8,15}$", ErrorMessage = "Please enter a valid phone number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Password")]
        [DataType(DataType.Password)]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string? Password { get; set; }

        [Display(Name = "Confirm Password")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string? ConfirmPassword { get; set; }

        [Display(Name = "Department")]
        public string? Department { get; set; }

        [Display(Name = "Position")]
        public string? Position { get; set; }

        [Display(Name = "Date of Birth")]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "Gender")]
        public string? Gender { get; set; }

        [Display(Name = "Address")]
        [StringLength(500)]
        public string? Address { get; set; }

        [Display(Name = "City")]
        [StringLength(100)]
        public string? City { get; set; }

        [Display(Name = "State")]
        [StringLength(100)]
        public string? State { get; set; }

        [Display(Name = "Zip Code")]
        [StringLength(20)]
        [DataType(DataType.PostalCode)]
        public string? ZipCode { get; set; }

        [Display(Name = "Country")]
        [StringLength(100)]
        public string? Country { get; set; }

        [Display(Name = "Base Salary")]
        [DataType(DataType.Currency)]
        [Range(0, 1000000, ErrorMessage = "Salary must be between 0 and 1,000,000")]
        public decimal? BaseSalary { get; set; }

        [Display(Name = "Commission Rate (%)")]
        [Range(0, 100, ErrorMessage = "Commission rate must be between 0 and 100")]
        public decimal? CommissionRate { get; set; }

        [Display(Name = "Hourly Rate")]
        [DataType(DataType.Currency)]
        [Range(0, 1000, ErrorMessage = "Hourly rate must be between 0 and 1000")]
        public decimal? HourlyRate { get; set; }

        [Display(Name = "Hire Date")]
        [DataType(DataType.Date)]
        public DateTime? HireDate { get; set; }

        [Display(Name = "Bank Name")]
        [StringLength(200)]
        public string? BankName { get; set; }

        [Display(Name = "Bank Account Number")]
        [StringLength(100)]
        public string? BankAccountNumber { get; set; }

        [Display(Name = "Tax Number")]
        [StringLength(50)]
        public string? TaxNumber { get; set; }

        [Display(Name = "Employee Code")]
        public string? EmployeeCode { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;
    }
}