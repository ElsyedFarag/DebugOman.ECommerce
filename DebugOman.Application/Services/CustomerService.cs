using System.Text;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<CustomerAddress> _addressRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<OrderLine> _orderLineRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CustomerService(
            IRepository<Customer> customerRepository,
            IRepository<CustomerAddress> addressRepository,
            IRepository<Order> orderRepository,
            IRepository<OrderLine> orderLineRepository,
            IUnitOfWork unitOfWork)
        {
            _customerRepository = customerRepository;
            _addressRepository = addressRepository;
            _orderRepository = orderRepository;
            _orderLineRepository = orderLineRepository;
            _unitOfWork = unitOfWork;
        }

        // ========================
        // Basic CRUD Operations
        // ========================

        public async Task<Customer> GetByIdAsync(int id)
        {
            return await _customerRepository.FirstOrDefaultAsync(
                predicate: c => c.Id == id && !c.IsDeleted,
                include: q => q
                    .Include(c => c.IdentityUser)
                    .Include(c => c.Addresses)
                    .Include(c => c.Orders),
                asNoTracking: true) ?? new Customer();
        }

        public async Task<IEnumerable<Customer>> GetAllAsync()
        {
            return await _customerRepository.GetAllAsync(
                predicate: c => !c.IsDeleted,
                include: q => q.Include(c => c.IdentityUser),
                orderBy: q => q.OrderByDescending(c => c.JoinDate),
                asNoTracking: true);
        }

        public async Task<Customer> CreateAsync(Customer customer)
        {
            if (!string.IsNullOrWhiteSpace(customer.Email) && !await IsEmailUniqueAsync(customer.Email))
                throw new Exception($"Customer with email '{customer.Email}' already exists");

            if (!string.IsNullOrWhiteSpace(customer.PhoneNumber) && !await IsPhoneUniqueAsync(customer.PhoneNumber))
                throw new Exception($"Customer with phone '{customer.PhoneNumber}' already exists");

            customer.CreatedAt = DateTime.UtcNow;
            customer.JoinDate = DateTime.UtcNow;
            customer.IsActive = true;
            customer.IsDeleted = false;
            customer.CreatedBy = "System";

            await _customerRepository.AddAsync(customer);
            await _unitOfWork.SaveChangesAsync();

            return customer;
        }

        public async Task UpdateAsync(Customer customer)
        {
            var existing = await _customerRepository.GetByIdAsync(customer.Id);
            if (existing == null)
                throw new Exception("Customer not found");

            if (!string.IsNullOrWhiteSpace(customer.Email) &&
                existing.Email != customer.Email &&
                !await IsEmailUniqueAsync(customer.Email, customer.Id))
                throw new Exception($"Customer with email '{customer.Email}' already exists");

            if (!string.IsNullOrWhiteSpace(customer.PhoneNumber) &&
                existing.PhoneNumber != customer.PhoneNumber &&
                !await IsPhoneUniqueAsync(customer.PhoneNumber, customer.Id))
                throw new Exception($"Customer with phone '{customer.PhoneNumber}' already exists");

            existing.FirstName = customer.FirstName;
            existing.LastName = customer.LastName;
            existing.Email = customer.Email;
            existing.PhoneNumber = customer.PhoneNumber;
            existing.Address = customer.Address;
            existing.City = customer.City;
            existing.State = customer.State;
            existing.ZipCode = customer.ZipCode;
            existing.Country = customer.Country;
            existing.Notes = customer.Notes;
            existing.DateOfBirth = customer.DateOfBirth;
            existing.Gender = customer.Gender;
            existing.IsActive = customer.IsActive;
            existing.IsVerified = customer.IsVerified;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = "System";

            _customerRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);
            if (customer == null)
                throw new Exception("Customer not found");

            _customerRepository.Delete(customer);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);
            if (customer == null)
                throw new Exception("Customer not found");

            customer.IsDeleted = true;
            customer.DeletedAt = DateTime.UtcNow;
            customer.UpdatedAt = DateTime.UtcNow;

            _customerRepository.Update(customer);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Query Operations
        // ========================

        public async Task<IEnumerable<Customer>> GetActiveCustomersAsync()
        {
            return await _customerRepository.GetAllAsync(
                predicate: c => c.IsActive && !c.IsDeleted,
                orderBy: q => q.OrderBy(c => c.FirstName),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Customer>> SearchCustomersAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllAsync();

            return await _customerRepository.GetAllAsync(
                predicate: c => !c.IsDeleted && (
                    c.FirstName.Contains(searchTerm) ||
                    c.LastName.Contains(searchTerm) ||
                    c.Email.Contains(searchTerm) ||
                    c.PhoneNumber.Contains(searchTerm) ||
                    c.Address.Contains(searchTerm)),
                orderBy: q => q.OrderBy(c => c.FirstName),
                asNoTracking: true);
        }

        public async Task<IEnumerable<Customer>> GetCustomersByJoinDateAsync(DateTime fromDate, DateTime toDate)
        {
            return await _customerRepository.GetAllAsync(
                predicate: c => !c.IsDeleted && c.JoinDate >= fromDate && c.JoinDate <= toDate,
                orderBy: q => q.OrderByDescending(c => c.JoinDate),
                asNoTracking: true);
        }

        public async Task<Customer?> GetCustomerByEmailAsync(string email)
        {
            return await _customerRepository.FirstOrDefaultAsync(
                predicate: c => c.Email == email && !c.IsDeleted,
                asNoTracking: true);
        }

        public async Task<Customer?> GetCustomerByPhoneAsync(string phone)
        {
            return await _customerRepository.FirstOrDefaultAsync(
                predicate: c => c.PhoneNumber == phone && !c.IsDeleted,
                asNoTracking: true);
        }

        public async Task<Customer?> GetCustomerByUserIdAsync(string identityUserId)
        {
            return await _customerRepository.FirstOrDefaultAsync(
                predicate: c => c.IdentityUserId == identityUserId && !c.IsDeleted,
                include: q => q.Include(c => c.IdentityUser),
                asNoTracking: true);
        }

        // ========================
        // Customer Address
        // ========================
        // ========================
        // Customer Address - Modified
        // ========================

        public async Task<CustomerAddress> AddAddressAsync(int customerId, CustomerAddress address)
        {
            var customer = await GetByIdAsync(customerId);
            if (customer == null || customer.Id == 0)
                throw new Exception("Customer not found");

            address.CustomerId = customerId;
            address.CreatedAt = DateTime.UtcNow;

            if (address.IsDefault)
            {
                await SetDefaultAddressAsync(customerId, 0, address.Type);
            }

            await _addressRepository.AddAsync(address);
            await _unitOfWork.SaveChangesAsync();

            return address;
        }

        public async Task UpdateAddressAsync(CustomerAddress address)
        {
            // استخدام FirstOrDefault بدون تتبع
            var existing = await _addressRepository.FirstOrDefaultAsync(
                a => a.Id == address.Id,
                asNoTracking: false); // جلب للتتبع للتحديث

            if (existing == null)
                throw new Exception("Address not found");

            existing.AddressLine1 = address.AddressLine1;
            existing.AddressLine2 = address.AddressLine2;
            existing.City = address.City;
            existing.State = address.State;
            existing.ZipCode = address.ZipCode;
            existing.Country = address.Country;
            existing.Type = address.Type;
            existing.IsDefault = address.IsDefault;

            if (address.IsDefault)
            {
                await SetDefaultAddressAsync(existing.CustomerId, existing.Id, existing.Type);
            }

            _addressRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAddressAsync(int addressId)
        {
            var address = await _addressRepository.FirstOrDefaultAsync(
                a => a.Id == addressId,
                asNoTracking: false);

            if (address != null)
            {
                _addressRepository.Delete(address);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task SetDefaultAddressAsync(int customerId, int addressId, AddressType type)
        {
            // جلب العناوين بدون تتبع ثم التحديد
            var addresses = await _addressRepository.GetAllAsync(
                a => a.CustomerId == customerId && a.Type == type,
                asNoTracking: false);

            foreach (var addr in addresses)
            {
                addr.IsDefault = (addr.Id == addressId);
                _addressRepository.Update(addr);
            }

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<CustomerAddress>> GetCustomerAddressesAsync(int customerId)
        {
            return await _addressRepository.GetAllAsync(
                predicate: a => a.CustomerId == customerId,
                orderBy: q => q.OrderByDescending(a => a.IsDefault).ThenBy(a => a.CreatedAt),
                asNoTracking: true);
        }

        // ========================
        // Customer Orders
        // ========================

        public async Task<IEnumerable<Order>> GetCustomerOrdersAsync(int customerId)
        {
            return await _orderRepository.GetAllAsync(
                predicate: o => o.CustomerId == customerId && !o.IsDeleted,
                include: q => q.Include(o => o.OrderLines).ThenInclude(ol => ol.Product),
                orderBy: q => q.OrderByDescending(o => o.OrderDate),
                asNoTracking: true);
        }

        public async Task<Order> GetOrderByIdAsync(int orderId)
        {
            return await _orderRepository.FirstOrDefaultAsync(
                predicate: o => o.Id == orderId && !o.IsDeleted,
                include: q => q
                    .Include(o => o.Customer)
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Product),
                asNoTracking: true) ?? new Order();
        }

        public async Task<Order> CreateOrderAsync(Order order)
        {
            // Generate order number
            order.OrderNumber = await GenerateOrderNumberAsync();
            order.OrderDate = DateTime.UtcNow;
            order.CreatedAt = DateTime.UtcNow;

            // Calculate totals
            order.SubTotal = order.OrderLines.Sum(ol => ol.TotalPrice);
            order.Tax = order.SubTotal * 0.05m; // 5% tax
            order.TotalAmount = order.SubTotal + order.Tax + order.ShippingCost;

            await _orderRepository.AddAsync(order);
            await _unitOfWork.SaveChangesAsync();

            // Update customer totals
            var customer = await GetByIdAsync(order.CustomerId ?? 0);
            if (customer != null && customer.Id != 0)
            {
                customer.TotalOrders++;
                customer.TotalSpent += order.TotalAmount;
                _customerRepository.Update(customer);
                await _unitOfWork.SaveChangesAsync();
            }

            return order;
        }

        public async Task UpdateOrderStatusAsync(int orderId, OrderStatus status)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            if (status == OrderStatus.Shipped)
                order.ShippedDate = DateTime.UtcNow;
            else if (status == OrderStatus.Delivered)
                order.DeliveredDate = DateTime.UtcNow;

            _orderRepository.Update(order);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Statistics
        // ========================

        public async Task<int> GetTotalCustomersCountAsync()
        {
            return await _customerRepository.CountAsync(c => !c.IsDeleted);
        }

        public async Task<int> GetActiveCustomersCountAsync()
        {
            return await _customerRepository.CountAsync(c => c.IsActive && !c.IsDeleted);
        }

        public async Task<decimal> GetTotalRevenueAsync()
        {
            var orders = await _orderRepository.GetAllAsync(
                predicate: o => o.Status == OrderStatus.Delivered && !o.IsDeleted,
                asNoTracking: true);
            return orders.Sum(o => o.TotalAmount);
        }

        public async Task<Dictionary<string, int>> GetCustomersByJoinMonthAsync(int year)
        {
            var customers = await _customerRepository.GetAllAsync(
                predicate: c => !c.IsDeleted && c.JoinDate.Year == year,
                asNoTracking: true);

            var monthlyCount = new Dictionary<string, int>();
            var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            for (int i = 1; i <= 12; i++)
            {
                monthlyCount[months[i - 1]] = customers.Count(c => c.JoinDate.Month == i);
            }

            return monthlyCount;
        }

        public async Task<Dictionary<string, decimal>> GetTopCustomersAsync(int count = 10)
        {
            var customers = await _customerRepository.GetAllAsync(
                predicate: c => !c.IsDeleted && c.TotalSpent > 0,
                orderBy: q => q.OrderByDescending(c => c.TotalSpent),
                asNoTracking: true);

            return customers.ToDictionary(
                c => c.FullName,
                c => c.TotalSpent);
        }

        // ========================
        // Validation
        // ========================

        public async Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null)
        {
            if (excludeId.HasValue)
            {
                return !await _customerRepository.ExistsAsync(c => c.Email == email && c.Id != excludeId.Value && !c.IsDeleted);
            }
            return !await _customerRepository.ExistsAsync(c => c.Email == email && !c.IsDeleted);
        }

        public async Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null)
        {
            if (excludeId.HasValue)
            {
                return !await _customerRepository.ExistsAsync(c => c.PhoneNumber == phone && c.Id != excludeId.Value && !c.IsDeleted);
            }
            return !await _customerRepository.ExistsAsync(c => c.PhoneNumber == phone && !c.IsDeleted);
        }

        // ========================
        // Bulk Operations
        // ========================

        public async Task BulkUpdateStatusAsync(IEnumerable<int> customerIds, bool isActive)
        {
            foreach (var id in customerIds)
            {
                var customer = await _customerRepository.GetByIdAsync(id);
                if (customer != null)
                {
                    customer.IsActive = isActive;
                    customer.UpdatedAt = DateTime.UtcNow;
                    _customerRepository.Update(customer);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkDeleteAsync(IEnumerable<int> customerIds)
        {
            foreach (var id in customerIds)
            {
                var customer = await _customerRepository.GetByIdAsync(id);
                if (customer != null)
                {
                    customer.IsDeleted = true;
                    customer.DeletedAt = DateTime.UtcNow;
                    customer.UpdatedAt = DateTime.UtcNow;
                    _customerRepository.Update(customer);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Export
        // ========================

        public async Task<byte[]> ExportCustomersToExcelAsync()
        {
            var customers = await GetAllAsync();

            var csv = new StringBuilder();
            csv.AppendLine("ID,First Name,Last Name,Email,Phone,Address,City,State,Zip Code,Country,Join Date,Total Orders,Total Spent,Status");

            foreach (var customer in customers)
            {
                csv.AppendLine($"\"{customer.Id}\",\"{customer.FirstName}\",\"{customer.LastName}\",\"{customer.Email}\",\"{customer.PhoneNumber}\",\"{customer.Address}\",\"{customer.City}\",\"{customer.State}\",\"{customer.ZipCode}\",\"{customer.Country}\",\"{customer.JoinDate:yyyy-MM-dd}\",{customer.TotalOrders},{customer.TotalSpent},\"{(customer.IsActive ? "Active" : "Inactive")}\"");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        // ========================
        // Private Helper Methods
        // ========================

        private async Task<string> GenerateOrderNumberAsync()
        {
            var today = DateTime.UtcNow;
            var prefix = $"ORD-{today:yyyyMMdd}";

            var lastOrder = await _orderRepository.GetAllAsync(
                predicate: o => o.OrderNumber.StartsWith(prefix),
                orderBy: q => q.OrderByDescending(o => o.Id),
                asNoTracking: true);

            var lastNumber = 0;
            if (lastOrder.Any())
            {
                var parts = lastOrder.First().OrderNumber.Split('-');
                if (parts.Length >= 3)
                    int.TryParse(parts[2], out lastNumber);
            }

            var newNumber = lastNumber + 1;
            return $"{prefix}-{newNumber:D4}";
        }
    }
}