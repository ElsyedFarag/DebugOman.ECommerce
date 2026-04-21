using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.Interfaces
{
    public interface ICustomerService
    {
        // Basic CRUD Operations
        Task<Customer> GetByIdAsync(int id);
        Task<IEnumerable<Customer>> GetAllAsync();
        Task<Customer> CreateAsync(Customer customer);
        Task UpdateAsync(Customer customer);
        Task DeleteAsync(int id);
        Task SoftDeleteAsync(int id);

        // Query Operations
        Task<IEnumerable<Customer>> GetActiveCustomersAsync();
        Task<IEnumerable<Customer>> SearchCustomersAsync(string searchTerm);
        Task<IEnumerable<Customer>> GetCustomersByJoinDateAsync(DateTime fromDate, DateTime toDate);
        Task<Customer?> GetCustomerByEmailAsync(string email);
        Task<Customer?> GetCustomerByPhoneAsync(string phone);
        Task<Customer?> GetCustomerByUserIdAsync(string identityUserId);

        // Customer Address
        Task<CustomerAddress> AddAddressAsync(int customerId, CustomerAddress address);
        Task UpdateAddressAsync(CustomerAddress address);
        Task DeleteAddressAsync(int addressId);
        Task SetDefaultAddressAsync(int customerId, int addressId, AddressType type);
        Task<IEnumerable<CustomerAddress>> GetCustomerAddressesAsync(int customerId);

        // Customer Orders
        Task<IEnumerable<Order>> GetCustomerOrdersAsync(int customerId);
        Task<Order> GetOrderByIdAsync(int orderId);
        Task<Order> CreateOrderAsync(Order order);
        Task UpdateOrderStatusAsync(int orderId, OrderStatus status);

        // Statistics
        Task<int> GetTotalCustomersCountAsync();
        Task<int> GetActiveCustomersCountAsync();
        Task<decimal> GetTotalRevenueAsync();
        Task<Dictionary<string, int>> GetCustomersByJoinMonthAsync(int year);
        Task<Dictionary<string, decimal>> GetTopCustomersAsync(int count = 10);

        // Validation
        Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null);
        Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null);

        // Bulk Operations
        Task BulkUpdateStatusAsync(IEnumerable<int> customerIds, bool isActive);
        Task BulkDeleteAsync(IEnumerable<int> customerIds);

        // Export
        Task<byte[]> ExportCustomersToExcelAsync();
    }
}