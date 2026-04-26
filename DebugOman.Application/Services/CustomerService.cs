using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Categories;
using DebugOman.Application.ViewModels.Customers;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DebugOman.Application.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly IUnitOfWork _unitOfWork;

        public CustomerService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // ========================
        // LIST / INDEX Operations
        // ========================
        public async Task<CustomersListViewModel> GetAllCustomersAsync(string searchTerm, string statusFilter, string verifiedFilter)
        {
            var query = _unitOfWork.Repository<Customer>()
                .Query()
                .Include(c => c.Addresses)
                .Include(c => c.Orders)
                .Where(c => !c.IsDeleted)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(c => c.FirstName.Contains(searchTerm) ||
                                         c.LastName.Contains(searchTerm) ||
                                         c.Email.Contains(searchTerm) ||
                                         c.PhoneNumber.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "all")
            {
                bool isActive = statusFilter == "active";
                query = query.Where(c => c.IsActive == isActive);
            }

            if (!string.IsNullOrEmpty(verifiedFilter) && verifiedFilter != "all")
            {
                bool isVerified = verifiedFilter == "verified";
                query = query.Where(c => c.IsVerified == isVerified);
            }

            var customers = await query
                .OrderByDescending(c => c.JoinDate)
                .ToListAsync();

            var customerList = customers.Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                FullName = c.FullName,
                Email = c.Email,
                PhoneNumber = c.PhoneNumber,
                JoinDate = c.JoinDate,
                IsActive = c.IsActive,
                IsVerified = c.IsVerified,
                TotalOrders = c.Orders?.Count ?? 0,
                TotalSpent = c.TotalSpent
            }).ToList();

            return new CustomersListViewModel
            {
                Customers = customerList,
                TotalCustomers = customerList.Count,
                ActiveCustomers = customerList.Count(c => c.IsActive),
                VerifiedCustomers = customerList.Count(c => c.IsVerified),
                TotalRevenue = customerList.Sum(c => c.TotalSpent)
            };
        }

        public async Task<IEnumerable<CustomerSelectListViewModel>> GetCategoriesSelectList()
        {
            return await _unitOfWork.Repository<Customer>()
                .Query()
                .Select(c => new CustomerSelectListViewModel
                {
                    Id = c.Id,
                    FullName = c.FullName
                })
                .ToListAsync();
        }
        // ========================
        // DETAILS Operations
        // ========================
        public async Task<CustomerDetailsViewModel?> GetCustomerDetailsByIdAsync(int id)
        {
            var customer = await _unitOfWork.Repository<Customer>()
                .FirstOrDefaultAsync(
                    predicate: c => c.Id == id && !c.IsDeleted,
                    include: q => q
                        .Include(c => c.Addresses)
                        .Include(c => c.Orders)
                            .ThenInclude(o => o.OrderLines)
                );

            if (customer == null)
                return null;

            return new CustomerDetailsViewModel
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                FullName = customer.FullName,
                Email = customer.Email,
                PhoneNumber = customer.PhoneNumber,
                Address = customer.Address,
                City = customer.City,
                State = customer.State,
                ZipCode = customer.ZipCode,
                Country = customer.Country,
                Notes = customer.Notes,
                JoinDate = customer.JoinDate,
                LastLoginDate = customer.LastLoginDate,
                IsActive = customer.IsActive,
                IsVerified = customer.IsVerified,
                TotalOrders = customer.Orders?.Count ?? 0,
                TotalSpent = customer.TotalSpent,
                Addresses = customer.Addresses?.Select(a => new CustomerAddressViewModel
                {
                    Id = a.Id,
                    Type = a.Type,
                    AddressLine1 = a.AddressLine1,
                    AddressLine2 = a.AddressLine2,
                    City = a.City,
                    State = a.State,
                    ZipCode = a.ZipCode,
                    Country = a.Country,
                    IsDefault = a.IsDefault
                }).ToList() ?? new(),
                RecentOrders = customer.Orders?
                    .OrderByDescending(o => o.OrderDate)
                    .Take(5)
                    .Select(o => new CustomerOrderSummaryViewModel
                    {
                        Id = o.Id,
                        OrderNumber = o.OrderNumber,
                        OrderDate = o.OrderDate,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status.ToString()
                    }).ToList() ?? new()
            };
        }

        // ========================
        // EDIT Operations
        // ========================
        public async Task<EditCustomerViewModel?> GetCustomerForEditByIdAsync(int id)
        {
            var customer = await _unitOfWork.Repository<Customer>()
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (customer == null)
                return null;

            return new EditCustomerViewModel
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Email = customer.Email,
                PhoneNumber = customer.PhoneNumber,
                Address = customer.Address,
                City = customer.City,
                State = customer.State,
                ZipCode = customer.ZipCode,
                Country = customer.Country,
                Notes = customer.Notes,
                IsActive = customer.IsActive,
                IsVerified = customer.IsVerified,
                JoinDate = customer.JoinDate,
                LastLoginDate = customer.LastLoginDate,
                TotalOrders = customer.TotalOrders,
                TotalSpent = customer.TotalSpent
            };
        }

        // ========================
        // CREATE Operations
        // ========================
        public async Task<int> CreateCustomerAsync(CreateCustomerViewModel model)
        {
            // Validation
            if (!string.IsNullOrWhiteSpace(model.Email) && !await IsEmailUniqueAsync(model.Email))
                throw new Exception($"Customer with email '{model.Email}' already exists");

            if (!string.IsNullOrWhiteSpace(model.PhoneNumber) && !await IsPhoneUniqueAsync(model.PhoneNumber))
                throw new Exception($"Customer with phone '{model.PhoneNumber}' already exists");

            var customer = new Customer
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                Address = model.Address,
                City = model.City,
                State = model.State,
                ZipCode = model.ZipCode,
                Country = model.Country,
                Notes = model.Notes,
                DateOfBirth = model.DateOfBirth,
                Gender = model.Gender,
                IsActive = model.IsActive,
                IsVerified = model.IsVerified,
                JoinDate = model.JoinDate ?? DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = model.CreatedBy,
                TotalSpent = 0,
                TotalOrders = 0,
                IsDeleted = false
            };

            await _unitOfWork.Repository<Customer>().AddAsync(customer);
            await _unitOfWork.SaveChangesAsync();

            return customer.Id;
        }

        // ========================
        // UPDATE Operations
        // ========================
        public async Task UpdateCustomerAsync(EditCustomerViewModel model)
        {
            var existing = await _unitOfWork.Repository<Customer>()
                .FirstOrDefaultAsync(x => x.Id == model.Id && !x.IsDeleted);

            if (existing == null)
                throw new Exception("Customer not found");

            // Validation
            if (!string.IsNullOrWhiteSpace(model.Email) &&
                existing.Email != model.Email &&
                !await IsEmailUniqueAsync(model.Email, model.Id))
                throw new Exception($"Customer with email '{model.Email}' already exists");

            if (!string.IsNullOrWhiteSpace(model.PhoneNumber) &&
                existing.PhoneNumber != model.PhoneNumber &&
                !await IsPhoneUniqueAsync(model.PhoneNumber, model.Id))
                throw new Exception($"Customer with phone '{model.PhoneNumber}' already exists");

            // Update fields
            existing.FirstName = model.FirstName;
            existing.LastName = model.LastName;
            existing.Email = model.Email;
            existing.PhoneNumber = model.PhoneNumber;
            existing.Address = model.Address;
            existing.City = model.City;
            existing.State = model.State;
            existing.ZipCode = model.ZipCode;
            existing.Country = model.Country;
            existing.Notes = model.Notes;
            existing.IsActive = model.IsActive;
            existing.IsVerified = model.IsVerified;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = model.UpdatedBy;

            _unitOfWork.Repository<Customer>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // DELETE Operations
        // ========================
        public async Task SoftDeleteCustomerAsync(int id)
        {
            var customer = await _unitOfWork.Repository<Customer>().GetByIdAsync(id);
            if (customer == null)
                throw new Exception("Customer not found");

            customer.IsDeleted = true;
            customer.DeletedAt = DateTime.UtcNow;
            customer.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Customer>().Update(customer);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> ToggleCustomerStatusAsync(int id)
        {
            var customer = await _unitOfWork.Repository<Customer>()
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (customer == null)
                return false;

            customer.IsActive = !customer.IsActive;
            customer.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // ========================
        // Address Operations
        // ========================
        public async Task<IEnumerable<CustomerAddressViewModel>> GetCustomerAddressesAsync(int customerId)
        {
            var addresses = await _unitOfWork.Repository<CustomerAddress>().GetAllAsync(
                predicate: a => a.CustomerId == customerId,
                orderBy: q => q.OrderByDescending(a => a.IsDefault).ThenBy(a => a.CreatedAt)
            );

            return addresses.Select(a => new CustomerAddressViewModel
            {
                Id = a.Id,
                CustomerId = a.CustomerId,
                AddressLine1 = a.AddressLine1,
                AddressLine2 = a.AddressLine2,
                City = a.City,
                State = a.State,
                ZipCode = a.ZipCode,
                Country = a.Country,
                IsDefault = a.IsDefault,
                Type = a.Type,
                CreatedAt = a.CreatedAt
            });
        }

        public async Task<UpdateCustomerAddressViewModel?> GetAddressForEditByIdAsync(int addressId, int customerId)
        {
            var address = await _unitOfWork.Repository<CustomerAddress>()
                .FirstOrDefaultAsync(a => a.Id == addressId && a.CustomerId == customerId);

            if (address == null)
                return null;

            return new UpdateCustomerAddressViewModel
            {
                Id = address.Id,
                CustomerId = address.CustomerId,
                AddressLine1 = address.AddressLine1,
                AddressLine2 = address.AddressLine2,
                City = address.City,
                State = address.State,
                ZipCode = address.ZipCode,
                Country = address.Country,
                IsDefault = address.IsDefault,
                Type = address.Type
            };
        }

        public async Task<CustomerAddressViewModel> AddAddressToCustomerAsync(AddCustomerAddressViewModel model)
        {
            var customer = await _unitOfWork.Repository<Customer>()
                .FirstOrDefaultAsync(x => x.Id == model.CustomerId && !x.IsDeleted);

            if (customer == null)
                throw new Exception("Customer not found");

            if (model.IsDefault)
            {
                await SetDefaultAddressForCustomerAsync(model.CustomerId, 0, model.Type);
            }

            var address = new CustomerAddress
            {
                CustomerId = model.CustomerId,
                AddressLine1 = model.AddressLine1,
                AddressLine2 = model.AddressLine2,
                City = model.City,
                State = model.State,
                ZipCode = model.ZipCode,
                Country = model.Country,
                IsDefault = model.IsDefault,
                Type = model.Type,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<CustomerAddress>().AddAsync(address);
            await _unitOfWork.SaveChangesAsync();

            return new CustomerAddressViewModel
            {
                Id = address.Id,
                CustomerId = address.CustomerId,
                AddressLine1 = address.AddressLine1,
                AddressLine2 = address.AddressLine2,
                City = address.City,
                State = address.State,
                ZipCode = address.ZipCode,
                Country = address.Country,
                IsDefault = address.IsDefault,
                Type = address.Type,
                CreatedAt = address.CreatedAt
            };
        }

        public async Task<CustomerAddressViewModel> UpdateCustomerAddressAsync(UpdateCustomerAddressViewModel model)
        {
            var existing = await _unitOfWork.Repository<CustomerAddress>()
                .FirstOrDefaultAsync(a => a.Id == model.Id);

            if (existing == null)
                throw new Exception("Address not found");

            existing.AddressLine1 = model.AddressLine1;
            existing.AddressLine2 = model.AddressLine2;
            existing.City = model.City;
            existing.State = model.State;
            existing.ZipCode = model.ZipCode;
            existing.Country = model.Country;
            existing.Type = model.Type;
            existing.IsDefault = model.IsDefault;

            if (model.IsDefault)
            {
                await SetDefaultAddressForCustomerAsync(existing.CustomerId, existing.Id, existing.Type);
            }

            _unitOfWork.Repository<CustomerAddress>().Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return new CustomerAddressViewModel
            {
                Id = existing.Id,
                CustomerId = existing.CustomerId,
                AddressLine1 = existing.AddressLine1,
                AddressLine2 = existing.AddressLine2,
                City = existing.City,
                State = existing.State,
                ZipCode = existing.ZipCode,
                Country = existing.Country,
                IsDefault = existing.IsDefault,
                Type = existing.Type,
                CreatedAt = existing.CreatedAt
            };
        }

        public async Task DeleteCustomerAddressAsync(int addressId)
        {
            var address = await _unitOfWork.Repository<CustomerAddress>()
                .FirstOrDefaultAsync(a => a.Id == addressId, asNoTracking: false);

            if (address != null)
            {
                _unitOfWork.Repository<CustomerAddress>().Delete(address);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task SetDefaultAddressForCustomerAsync(int customerId, int addressId, AddressType type)
        {
            var addresses = await _unitOfWork.Repository<CustomerAddress>().GetAllAsync(
                a => a.CustomerId == customerId && a.Type == type,
                asNoTracking: false);

            foreach (var addr in addresses)
            {
                addr.IsDefault = (addr.Id == addressId);
                _unitOfWork.Repository<CustomerAddress>().Update(addr);
            }

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<SelectList> GetAddressTypeSelectList(object? selectedValue = null)
        {
            var types = Enum.GetValues(typeof(AddressType))
                .Cast<AddressType>()
                .Select(t => new { Value = (int)t, Text = t.ToString() });

            return new SelectList(types, "Value", "Text", selectedValue);
        }

        // ========================
        // Orders Operations
        // ========================
        public async Task<IEnumerable<CustomerOrderSummaryViewModel>> GetCustomerOrdersAsync(int customerId)
        {
            var orders = await _unitOfWork.Repository<Order>().GetAllAsync(
                predicate: o => o.CustomerId == customerId && !o.IsDeleted,
                orderBy: q => q.OrderByDescending(o => o.OrderDate)
            );

            return orders.Select(o => new CustomerOrderSummaryViewModel
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                TotalAmount = o.TotalAmount,
                Status = o.Status.ToString(),
                ItemsCount = o.OrderLines?.Count ?? 0
            });
        }

        public async Task<CustomerOrderDetailsViewModel?> GetCustomerOrderDetailsByIdAsync(int orderId)
        {
            var order = await _unitOfWork.Repository<Order>()
                .FirstOrDefaultAsync(
                    predicate: o => o.Id == orderId && !o.IsDeleted,
                    include: q => q
                        .Include(o => o.Customer)
                        .Include(o => o.OrderLines)
                            .ThenInclude(ol => ol.Product)
                );

            if (order == null)
                return null;

            return new CustomerOrderDetailsViewModel
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                OrderDate = order.OrderDate,
                Status = order.Status,
                CustomerId = order.CustomerId ?? 0,
                CustomerName = order.Customer?.FullName ?? "-",
                SubTotal = order.SubTotal,
                Tax = order.Tax,
                ShippingCost = order.ShippingCost,
                TotalAmount = order.TotalAmount,
                ShippingMethod = order.ShippingMethod,
                PaymentMethod = order.PaymentMethod,
                ShippedDate = order.ShippedDate,
                DeliveredDate = order.DeliveredDate,
                Notes = order.Notes,
                OrderLines = order.OrderLines?.Select(ol => new CustomerOrderLineViewModel
                {
                    ProductId = ol.ProductId,
                    ProductName = ol.Product?.Name,
                    Sku = ol.Product?.Sku,
                    Quantity = ol.Quantity,
                    UnitPrice = ol.UnitPrice,
                    TotalPrice = ol.TotalPrice
                }).ToList() ?? new()
            };
        }

        public async Task UpdateCustomerOrderStatusAsync(int orderId, OrderStatus status)
        {
            var order = await _unitOfWork.Repository<Order>().GetByIdAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Order>().Update(order);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Reports Operations
        // ========================

        public async Task<CustomerReportsViewModel> GetCustomerReportsDataAsync(DateTime? dateFrom = null, DateTime? dateTo = null)
        {
            var query = _unitOfWork.Repository<Customer>()
                .Query()
                .Where(c => !c.IsDeleted);

            if (dateFrom.HasValue)
                query = query.Where(c => c.JoinDate >= dateFrom.Value);

            if (dateTo.HasValue)
                query = query.Where(c => c.JoinDate <= dateTo.Value);

            var customers = await query.ToListAsync();

            // Calculate statistics
            var totalCustomers = customers.Count;
            var activeCustomers = customers.Count(c => c.IsActive);
            var verifiedCustomers = customers.Count(c => c.IsVerified);

            // Revenue calculations (simplified - adjust based on your actual data structure)
            var totalRevenue = customers.Sum(c => c.TotalSpent);

            // Monthly statistics
            var monthlyStats = new Dictionary<string, int>();
            for (int i = 1; i <= 12; i++)
            {
                var monthName = new DateTime(DateTime.Now.Year, i, 1).ToString("MMM");
                monthlyStats[monthName] = customers.Count(c => c.JoinDate.Month == i && c.JoinDate.Year == DateTime.Now.Year);
            }

            // Top customers
            var topCustomers = customers
                .Where(c => c.TotalSpent > 0)
                .OrderByDescending(c => c.TotalSpent)
                .Take(10)
                .ToDictionary(c => c.FullName, c => c.TotalSpent);

            // Country distribution
            var customerByCountry = customers
                .Where(c => !string.IsNullOrEmpty(c.Country))
                .GroupBy(c => c.Country)
                .ToDictionary(g => g.Key, g => g.Count());

            return new CustomerReportsViewModel
            {
                TotalCustomers = totalCustomers,
                ActiveCustomers = activeCustomers,
                InactiveCustomers = totalCustomers - activeCustomers,
                VerifiedCustomers = verifiedCustomers,
                UnverifiedCustomers = totalCustomers - verifiedCustomers,
                TotalRevenue = totalRevenue,
                RevenueThisMonth = customers.Where(c => c.JoinDate.Month == DateTime.Now.Month && c.JoinDate.Year == DateTime.Now.Year).Sum(c => c.TotalSpent),
                RevenueLastMonth = customers.Where(c => c.JoinDate.Month == DateTime.Now.AddMonths(-1).Month && c.JoinDate.Year == DateTime.Now.Year).Sum(c => c.TotalSpent),
                NewCustomersThisMonth = customers.Count(c => c.JoinDate.Month == DateTime.Now.Month && c.JoinDate.Year == DateTime.Now.Year),
                NewCustomersLastMonth = customers.Count(c => c.JoinDate.Month == DateTime.Now.AddMonths(-1).Month && c.JoinDate.Year == DateTime.Now.Year),
                MonthlyStats = monthlyStats,
                TopCustomers = topCustomers,
                CustomerByCountry = customerByCountry,
                RecentActivities = await GetRecentActivitiesAsync(),
                RecentOrders = await GetRecentOrdersAsync()
            };
        }

        // ========================
        // Statistics
        // ========================
        public async Task<int> GetTotalCustomersCountAsync()
        {
            return await _unitOfWork.Repository<Customer>().CountAsync(c => !c.IsDeleted);
        }

        public async Task<int> GetActiveCustomersCountAsync()
        {
            return await _unitOfWork.Repository<Customer>().CountAsync(c => c.IsActive && !c.IsDeleted);
        }

        public async Task<decimal> GetTotalRevenueAsync()
        {
            var orders = await _unitOfWork.Repository<Order>().GetAllAsync(
                predicate: o => o.Status == OrderStatus.Delivered && !o.IsDeleted);
            return orders.Sum(o => o.TotalAmount);
        }

        public async Task<Dictionary<string, int>> GetCustomersByJoinMonthAsync(int year)
        {
            var customers = await _unitOfWork.Repository<Customer>().GetAllAsync(
                predicate: c => !c.IsDeleted && c.JoinDate.Year == year);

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
            var customers = await _unitOfWork.Repository<Customer>()
                .GetAllAsync(
                    predicate: c => !c.IsDeleted && c.TotalSpent > 0,
                    orderBy: q => q.OrderByDescending(c => c.TotalSpent),
                    asNoTracking: true);

            var topCustomers = customers.Take(count);

            return topCustomers.ToDictionary(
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
                return !await _unitOfWork.Repository<Customer>().ExistsAsync(c => c.Email == email && c.Id != excludeId.Value && !c.IsDeleted);
            }
            return !await _unitOfWork.Repository<Customer>().ExistsAsync(c => c.Email == email && !c.IsDeleted);
        }

        public async Task<bool> IsPhoneUniqueAsync(string phone, int? excludeId = null)
        {
            if (excludeId.HasValue)
            {
                return !await _unitOfWork.Repository<Customer>().ExistsAsync(c => c.PhoneNumber == phone && c.Id != excludeId.Value && !c.IsDeleted);
            }
            return !await _unitOfWork.Repository<Customer>().ExistsAsync(c => c.PhoneNumber == phone && !c.IsDeleted);
        }

        // ========================
        // Bulk Operations
        // ========================
        public async Task BulkUpdateCustomerStatusAsync(IEnumerable<int> customerIds, bool isActive)
        {
            foreach (var id in customerIds)
            {
                var customer = await _unitOfWork.Repository<Customer>().GetByIdAsync(id);
                if (customer != null)
                {
                    customer.IsActive = isActive;
                    customer.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Customer>().Update(customer);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task BulkDeleteCustomersAsync(IEnumerable<int> customerIds)
        {
            foreach (var id in customerIds)
            {
                var customer = await _unitOfWork.Repository<Customer>().GetByIdAsync(id);
                if (customer != null)
                {
                    customer.IsDeleted = true;
                    customer.DeletedAt = DateTime.UtcNow;
                    customer.UpdatedAt = DateTime.UtcNow;
                    _unitOfWork.Repository<Customer>().Update(customer);
                }
            }
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Export Operations
        // ========================
        public async Task<string> ExportCustomersToCsvAsync()
        {
            var customers = await _unitOfWork.Repository<Customer>()
                .GetAllAsync(predicate: c => !c.IsDeleted, orderBy: q => q.OrderBy(c => c.Id));

            var csv = new StringBuilder();
            csv.AppendLine("ID,First Name,Last Name,Email,Phone,Join Date,Is Active,Total Orders,Total Spent");

            foreach (var customer in customers)
            {
                csv.AppendLine($"\"{customer.Id}\",\"{customer.FirstName}\",\"{customer.LastName}\",\"{customer.Email}\",\"{customer.PhoneNumber}\",\"{customer.JoinDate:yyyy-MM-dd}\",\"{customer.IsActive}\",\"{customer.TotalOrders}\",\"{customer.TotalSpent}\"");
            }

            return csv.ToString();
        }


        // ========================
        // Helper Methods for Reports
        // ========================

        /// <summary>
        /// Get recent customer activities (registrations, orders, logins, etc.)
        /// </summary>
        private async Task<List<CustomerActivityViewModel>> GetRecentActivitiesAsync()
        {
            var activities = new List<CustomerActivityViewModel>();

            // 1. Get recent customer registrations (last 10)
            var recentRegistrations = await _unitOfWork.Repository<Customer>()
                .Where(c => !c.IsDeleted)
                .OrderByDescending(c => c.JoinDate)
                .Take(5)
                .Select(c => new CustomerActivityViewModel
                {
                    CustomerId = c.Id,
                    CustomerName = c.FullName,
                    ActivityType = "Register",
                    ActivityDate = c.JoinDate,
                    Description = $"New customer registered"
                })
                .ToListAsync();

            activities.AddRange(recentRegistrations);

            // 2. Get recent orders (last 10)
            var recentOrdersActivity = await _unitOfWork.Repository<Order>()
                .Where(o => !o.IsDeleted)
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .Select(o => new CustomerActivityViewModel
                {
                    CustomerId = o.CustomerId ?? 0,
                    CustomerName = o.Customer != null ? o.Customer.FullName : "Unknown",
                    ActivityType = "Order",
                    ActivityDate = o.OrderDate,
                    Description = $"Placed order #{o.OrderNumber} for {o.TotalAmount:C}"
                })
                .ToListAsync();

            activities.AddRange(recentOrdersActivity);


            // Sort by date (most recent first) and take top 10
            return activities
                .OrderByDescending(a => a.ActivityDate)
                .Take(10)
                .ToList();
        }

        /// <summary>
        /// Get recent orders for display in reports
        /// </summary>
        private async Task<List<CustomerOrderSummaryViewModel>> GetRecentOrdersAsync()
        {
            var recentOrders = await _unitOfWork.Repository<Order>()
                .Where(o => !o.IsDeleted)
                .Include(o => o.Customer)
                .Include(o => o.OrderLines)
                .OrderByDescending(o => o.OrderDate)
                .Take(10)
                .Select(o => new CustomerOrderSummaryViewModel
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status.ToString(),
                    ItemsCount = o.OrderLines != null ? o.OrderLines.Count : 0,
                    ShippingMethod = o.ShippingMethod,
                    ShippedDate = o.ShippedDate
                })
                .ToListAsync();

            return recentOrders;
        }
    }
}