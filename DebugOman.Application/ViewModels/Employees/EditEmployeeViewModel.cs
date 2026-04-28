using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Employees
{
    public class EditEmployeeViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [Display(Name = "First Name")]
        [StringLength(100, MinimumLength = 2)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required")]
        [Display(Name = "Last Name")]
        [StringLength(100, MinimumLength = 2)]
        public string LastName { get; set; } = string.Empty;

        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";

        [EmailAddress(ErrorMessage = "Invalid email address")]
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Display(Name = "Phone Number")]
        [Phone(ErrorMessage = "Invalid phone number")]
        public string? PhoneNumber { get; set; }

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
        public string? ZipCode { get; set; }

        [Display(Name = "Country")]
        [StringLength(100)]
        public string? Country { get; set; }

        [Display(Name = "Base Salary")]
        [DataType(DataType.Currency)]
        [Range(0, 1000000)]
        public decimal? BaseSalary { get; set; }

        [Display(Name = "Commission Rate (%)")]
        [Range(0, 100)]
        public decimal? CommissionRate { get; set; }

        [Display(Name = "Hourly Rate")]
        [DataType(DataType.Currency)]
        [Range(0, 1000)]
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

        [Display(Name = "Identity User ID")]
        public string? IdentityUserId { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; }

        [Display(Name = "Is Verified")]
        public bool IsVerified { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }

        [Display(Name = "Last Login At")]
        public DateTime? LastLoginAt { get; set; }
    }
}