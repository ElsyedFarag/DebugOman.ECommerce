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
    public enum AttendanceStatus
    {
        Present,
        Absent,
        Late,
        HalfDay,
        Holiday,
        Vacation,
        Sick
    }

    public class Attendance
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public virtual Employee? Employee { get; set; }

        public DateTime Date { get; set; }

        public TimeSpan? CheckInTime { get; set; }
        public TimeSpan? CheckOutTime { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal TotalHours { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal OvertimeHours { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal LateMinutes { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal EarlyLeaveMinutes { get; set; }

        public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;

        [MaxLength(500)]
        public string? Notes { get; set; }

        public bool IsApproved { get; set; } = false;
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }

    public enum CommissionType
    {
        Sales,
        Order,
        Performance,
        Project,
        Other
    }

    public class Commission
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public virtual Employee? Employee { get; set; }

        public int? OrderId { get; set; }
        [ForeignKey(nameof(OrderId))]
        public virtual Order? Order { get; set; }

        public CommissionType Type { get; set; } = CommissionType.Sales;

        [MaxLength(200)]
        public string? Title { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal Rate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public DateTime CommissionDate { get; set; } = DateTime.UtcNow;

        public bool IsPaid { get; set; } = false;
        public DateTime? PaidDate { get; set; }
        public string? PaymentReference { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }

    public enum BonusType
    {
        Performance,
        Holiday,
        Achievement,
        Referral,
        Special,
        YearEnd
    }

    public class Bonus
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public virtual Employee? Employee { get; set; }

        public BonusType Type { get; set; }

        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }

        public DateTime BonusDate { get; set; } = DateTime.UtcNow;

        public bool IsPaid { get; set; } = false;
        public DateTime? PaidDate { get; set; }

        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }

    public enum DeductionType
    {
        Absence,
        Late,
        Loan,
        Advance,
        Penalty,
        Tax,
        SocialSecurity,
        HealthInsurance,
        Other
    }

    public class Deduction
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public virtual Employee? Employee { get; set; }

        public DeductionType Type { get; set; }

        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }

        public DateTime DeductionDate { get; set; } = DateTime.UtcNow;

        public bool IsDeducted { get; set; } = false;
        public DateTime? DeductedDate { get; set; }

        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
    public enum SalaryStatus
    {
        Pending,
        Approved,
        Paid,
        Cancelled
    }

    public class Salary
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public virtual Employee? Employee { get; set; }

        public int Year { get; set; }
        public int Month { get; set; }

        [MaxLength(20)]
        public string? MonthName { get; set; }

        // Earnings
        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseSalary { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalCommissions { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalBonuses { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal OvertimeAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalEarnings { get; set; }

        // Deductions
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalDeductions { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal SocialSecurity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal HealthInsurance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal LoanDeduction { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AbsenceDeduction { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal LateDeduction { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal NetSalary { get; set; }

        // Attendance Summary
        public int TotalWorkDays { get; set; }
        public int TotalPresentDays { get; set; }
        public int TotalAbsentDays { get; set; }
        public int TotalLateDays { get; set; }
        public int TotalOvertimeHours { get; set; }

        public SalaryStatus Status { get; set; } = SalaryStatus.Pending;

        public DateTime? PaymentDate { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentReference { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public string? CreatedBy { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}