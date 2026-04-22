using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{

    public class Employee
    {
        [Key]
        public int Id { get; set; }

        // Identity User relationship
        [ForeignKey(nameof(IdentityUser))]
        public string? IdentityUserId { get; set; }

        [Display(Name = "User Account")]
        public virtual IdentityUser? IdentityUser { get; set; }

        [Required, MaxLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string LastName { get; set; } = string.Empty;

        [NotMapped]
        public string FullName => $"{FirstName} {LastName}".Trim();

        // Employee Code
        [Required, MaxLength(20)]
        public string EmployeeCode { get; set; } = string.Empty;

        // Department
        [MaxLength(100)]
        public string? Department { get; set; }

        [MaxLength(100)]
        public string? Position { get; set; }

        // Status
        public bool IsActive { get; set; } = true;
        public bool IsVerified { get; set; } = false;

        // Dates
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public DateTime? HireDate { get; set; }

        // Contact Info
        [MaxLength(200)]
        [EmailAddress]
        public string? Email { get; set; }

        [MaxLength(50)]
        [Phone]
        public string? PhoneNumber { get; set; }

        [MaxLength(300)]
        public string? Address { get; set; }

        [MaxLength(100)]
        public string? City { get; set; }

        [MaxLength(100)]
        public string? State { get; set; }

        [MaxLength(20)]
        public string? ZipCode { get; set; }

        [MaxLength(100)]
        public string? Country { get; set; }

        [MaxLength(20)]
        public string? Gender { get; set; }

        // Work Info
        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseSalary { get; set; } = 0;

        [Column(TypeName = "decimal(5,2)")]
        public decimal CommissionRate { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal HourlyRate { get; set; } = 0;

        // Bank Info
        [MaxLength(50)]
        public string? BankName { get; set; }

        [MaxLength(50)]
        public string? BankAccountNumber { get; set; }

        [MaxLength(50)]
        public string? TaxNumber { get; set; }

        // Relations
        public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
        public virtual ICollection<Salary> Salaries { get; set; } = new List<Salary>();
        public virtual ICollection<Commission> Commissions { get; set; } = new List<Commission>();
        public virtual ICollection<CommissionTransaction> CommissionTransactions { get; set; } = new List<CommissionTransaction>();
        public virtual ICollection<Bonus> Bonuses { get; set; } = new List<Bonus>();
        public virtual ICollection<Deduction> Deductions { get; set; } = new List<Deduction>();

    }
}