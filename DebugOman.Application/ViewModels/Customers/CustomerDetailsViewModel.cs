using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerDetailsViewModel
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? ZipCode { get; set; }
        public string? Country { get; set; }
        public string? Notes { get; set; }

        // Account Info
        public DateTime JoinDate { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsVerified { get; set; }

        // Statistics
        public int TotalOrders { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal AverageOrderValue => TotalOrders > 0 ? TotalSpent / TotalOrders : 0;

        // Related Data
        public List<CustomerAddressViewModel> Addresses { get; set; } = new();
        public List<CustomerOrderSummaryViewModel> RecentOrders { get; set; } = new();

        // Audit
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }

        // Computed properties
        public string FormattedJoinDate => JoinDate.ToString("yyyy-MM-dd");
        public string FormattedTotalSpent => TotalSpent.ToString("C");
        public string FormattedAverageOrderValue => AverageOrderValue.ToString("C");
        public string StatusBadgeClass => IsActive ? "badge bg-success" : "badge bg-danger";
        public string VerifiedBadgeClass => IsVerified ? "badge bg-success" : "badge bg-warning text-dark";
        public string VerifiedText => IsVerified ? "Verified" : "Not Verified";
    }
}