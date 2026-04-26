using DebugOman.Application.ViewModels.Customers;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Application.Interfaces
{
    public interface ICustomerService
    {
        // List/Index
        Task<CustomersListViewModel> GetAllCustomersAsync(string searchTerm, string statusFilter, string verifiedFilter);
        Task<IEnumerable<CustomerSelectListViewModel>> GetCategoriesSelectList();
        // Details
        Task<CustomerDetailsViewModel?> GetCustomerDetailsByIdAsync(int id);

        // Edit
        Task<EditCustomerViewModel?> GetCustomerForEditByIdAsync(int id);
        Task UpdateCustomerAsync(EditCustomerViewModel model);

        // Create
        Task<int> CreateCustomerAsync(CreateCustomerViewModel model);

        // Delete
        Task SoftDeleteCustomerAsync(int id);
        Task<bool> ToggleCustomerStatusAsync(int id);

        // Address
        Task<IEnumerable<CustomerAddressViewModel>> GetCustomerAddressesAsync(int customerId);
        Task<UpdateCustomerAddressViewModel?> GetAddressForEditByIdAsync(int addressId, int customerId);
        Task<CustomerAddressViewModel> AddAddressToCustomerAsync(AddCustomerAddressViewModel model);
        Task<CustomerAddressViewModel> UpdateCustomerAddressAsync(UpdateCustomerAddressViewModel model);
        Task DeleteCustomerAddressAsync(int addressId);
        Task SetDefaultAddressForCustomerAsync(int customerId, int addressId, AddressType type);
        Task<SelectList> GetAddressTypeSelectList(object? selectedValue = null);

        // Orders
        Task<IEnumerable<CustomerOrderSummaryViewModel>> GetCustomerOrdersAsync(int customerId);
        Task<CustomerOrderDetailsViewModel?> GetCustomerOrderDetailsByIdAsync(int orderId);
        Task UpdateCustomerOrderStatusAsync(int orderId, OrderStatus status);

        // Reports
        Task<CustomerReportsViewModel> GetCustomerReportsDataAsync(DateTime? dateFrom = null, DateTime? dateTo = null);

        // Statistics
        Task<int> GetTotalCustomersCountAsync();
        Task<int> GetActiveCustomersCountAsync();
        Task<decimal> GetTotalRevenueAsync();
        Task<Dictionary<string, int>> GetCustomersByJoinMonthAsync(int year);
        Task<Dictionary<string, decimal>> GetTopCustomersAsync(int count = 10);

        // Validation
        Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null);
        Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null);

        // Bulk
        Task BulkUpdateCustomerStatusAsync(IEnumerable<int> customerIds, bool isActive);
        Task BulkDeleteCustomersAsync(IEnumerable<int> customerIds);

        // Export
        Task<string> ExportCustomersToCsvAsync();
    }
}