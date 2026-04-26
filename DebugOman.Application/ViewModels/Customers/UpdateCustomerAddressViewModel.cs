using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Customers
{
    public class UpdateCustomerAddressViewModel
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "Address type is required")]
        [Display(Name = "Address Type")]
        public AddressType Type { get; set; }

        [Required(ErrorMessage = "Address line 1 is required")]
        [StringLength(255, ErrorMessage = "Address line 1 cannot exceed 255 characters")]
        [Display(Name = "Address Line 1")]
        public string AddressLine1 { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Address line 2 cannot exceed 255 characters")]
        [Display(Name = "Address Line 2")]
        public string? AddressLine2 { get; set; }

        [Required(ErrorMessage = "City is required")]
        [StringLength(100, ErrorMessage = "City cannot exceed 100 characters")]
        [Display(Name = "City")]
        public string City { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "State cannot exceed 100 characters")]
        [Display(Name = "State/Province")]
        public string? State { get; set; }

        [StringLength(20, ErrorMessage = "ZIP code cannot exceed 20 characters")]
        [Display(Name = "ZIP/Postal Code")]
        public string? ZipCode { get; set; }

        [Required(ErrorMessage = "Country is required")]
        [StringLength(100, ErrorMessage = "Country cannot exceed 100 characters")]
        [Display(Name = "Country")]
        public string Country { get; set; } = string.Empty;

        [Display(Name = "Set as Default")]
        public bool IsDefault { get; set; }
    }
}