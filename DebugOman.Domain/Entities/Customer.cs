using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class Customer
    {
        [Key]
        public int Id { get; set; }

        // Identity User relationship
        [ForeignKey(nameof(IdentityUser))]
        public string? IdentityUserId { get; set; }

        [Display(Name = "User Account")]
        public virtual IdentityUser? IdentityUser { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [MaxLength(100, ErrorMessage = "First name cannot exceed 100 characters")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [MaxLength(100, ErrorMessage = "Last name cannot exceed 100 characters")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [NotMapped]
        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";

        [EmailAddress]
        [MaxLength(200)]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [Phone]
        [MaxLength(50)]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [MaxLength(500)]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        [MaxLength(100)]
        [Display(Name = "City")]
        public string? City { get; set; }

        [MaxLength(100)]
        [Display(Name = "State/Province")]
        public string? State { get; set; }

        [MaxLength(20)]
        [Display(Name = "Zip/Postal Code")]
        public string? ZipCode { get; set; }

        [MaxLength(100)]
        [Display(Name = "Country")]
        public string? Country { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Is Verified")]
        public bool IsVerified { get; set; } = false;

        [Display(Name = "Join Date")]
        [DataType(DataType.DateTime)]
        public DateTime JoinDate { get; set; } = DateTime.UtcNow;

        [Display(Name = "Last Login Date")]
        [DataType(DataType.DateTime)]
        public DateTime? LastLoginDate { get; set; }

        [Display(Name = "Total Orders")]
        public int TotalOrders { get; set; } = 0;

        [Display(Name = "Total Spent")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalSpent { get; set; } = 0;

        [Display(Name = "Notes")]
        [MaxLength(1000)]
        public string? Notes { get; set; }

        [Display(Name = "Date of Birth")]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "Gender")]
        [MaxLength(20)]
        public string? Gender { get; set; }

        // Soft Delete
        [Display(Name = "Is Deleted")]
        public bool IsDeleted { get; set; } = false;

        [Display(Name = "Deleted At")]
        [DataType(DataType.DateTime)]
        public DateTime? DeletedAt { get; set; }

        // Audit
        [Display(Name = "Created At")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Updated At")]
        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        [MaxLength(100)]
        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        [MaxLength(100)]
        [Display(Name = "Updated By")]
        public string? UpdatedBy { get; set; }

        // Navigation Properties
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
        public virtual ICollection<CustomerAddress> Addresses { get; set; } = new List<CustomerAddress>();
    }
}