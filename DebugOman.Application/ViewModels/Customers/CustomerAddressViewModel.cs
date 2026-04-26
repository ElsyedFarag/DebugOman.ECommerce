using DebugOman.Domain.Enums;

namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerAddressViewModel
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public AddressType Type { get; set; }
        public string AddressLine1 { get; set; } = string.Empty;
        public string? AddressLine2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string? State { get; set; }
        public string? ZipCode { get; set; }
        public string Country { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public DateTime CreatedAt { get; set; }

        // Computed property for display
        public string FullAddress => $"{AddressLine1}{(string.IsNullOrEmpty(AddressLine2) ? "" : $", {AddressLine2}")}, {City}, {State}, {Country} {ZipCode}".Trim();
    }
}