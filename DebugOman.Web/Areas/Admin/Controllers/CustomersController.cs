using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CustomersController : Controller
    {
        private readonly ICustomerService _customerService;

        public CustomersController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        // ========================
        // Index - List all customers
        // ========================
        public async Task<IActionResult> Index(string search = "", string status = "all", int page = 1)
        {
            int pageSize = 10;
            IEnumerable<Customer> customers;

            if (!string.IsNullOrWhiteSpace(search))
            {
                customers = await _customerService.SearchCustomersAsync(search);
            }
            else if (status == "active")
            {
                customers = await _customerService.GetActiveCustomersAsync();
            }
            else
            {
                customers = await _customerService.GetAllAsync();
            }

            var totalCount = customers.Count();
            var pagedCustomers = customers.Skip((page - 1) * pageSize).Take(pageSize);

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.SearchTerm = search;
            ViewBag.StatusFilter = status;
            ViewBag.TotalCount = totalCount;

            return View(pagedCustomers);
        }

        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            var addresses = await _customerService.GetCustomerAddressesAsync(id);
            var orders = await _customerService.GetCustomerOrdersAsync(id);

            ViewBag.Addresses = addresses;
            ViewBag.Orders = orders;
            ViewBag.TotalOrders = orders.Count();
            ViewBag.TotalSpent = orders.Sum(o => o.TotalAmount);

            return View(customer);
        }

        // ========================
        // Create
        // ========================
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer customer)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _customerService.CreateAsync(customer);
                    TempData["Success"] = "Customer created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(customer);
        }

        // ========================
        // Edit
        // ========================
        public async Task<IActionResult> Edit(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Customer customer)
        {
            if (id != customer.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _customerService.UpdateAsync(customer);
                    TempData["Success"] = "Customer updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(customer);
        }

        // ========================
        // Delete
        // ========================
        public async Task<IActionResult> Delete(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            return View(customer);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _customerService.SoftDeleteAsync(id);
                TempData["Success"] = "Customer deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // ========================
        // Address Management
        // ========================
        public async Task<IActionResult> Addresses(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            var addresses = await _customerService.GetCustomerAddressesAsync(id);
            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customer.Id;

            return View(addresses);
        }

        [HttpGet]
        public async Task<IActionResult> AddAddress(int customerId)
        {
            var customer = await _customerService.GetByIdAsync(customerId);
            if (customer == null)
                return NotFound();

            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customerId;

            ViewBag.AddressTypes = new SelectList(Enum.GetValues(typeof(AddressType)));

            return View(new CustomerAddress
            {
                CustomerId = customerId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress(CustomerAddress address)
        {
            ModelState.Remove(nameof(address.Customer));

            if (!ModelState.IsValid)
            {
                ViewBag.AddressTypes = new SelectList(Enum.GetValues(typeof(AddressType)));
                ViewBag.CustomerId = address.CustomerId;

                var customer = await _customerService.GetByIdAsync(address.CustomerId);
                ViewBag.CustomerName = customer?.FullName;

                return View(address); 
            }

            try
            {
                await _customerService.AddAddressAsync(address.CustomerId, address);

                TempData["Success"] = "Address added successfully!";
                return RedirectToAction(nameof(Addresses), new { id = address.CustomerId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);

                ViewBag.AddressTypes = new SelectList(Enum.GetValues(typeof(AddressType)));
                return View(address);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditAddress(int id , int customerId)
        {
            var addresses = await _customerService.GetCustomerAddressesAsync(customerId);
            var address = addresses.FirstOrDefault(a => a.Id == id);

            if (address == null)
                return NotFound();

            ViewBag.AddressTypes = new SelectList(Enum.GetValues(typeof(AddressType)), address.Type);
            return View(address);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAddress(int id, CustomerAddress address)
        {
            if (id != address.Id)
                return NotFound();
            ModelState.Remove(nameof(address.Customer));

            if (ModelState.IsValid)
            {
                try
                {
                    await _customerService.UpdateAddressAsync(address);
                    TempData["Success"] = "Address updated successfully!";
                    return RedirectToAction(nameof(Addresses), new { id = address.CustomerId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            ViewBag.AddressTypes = new SelectList(Enum.GetValues(typeof(AddressType)), address.Type);
            return View(address);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAddress(int id)
        {
            await _customerService.DeleteAddressAsync(id);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> SetDefaultAddress(int customerId, int addressId, AddressType type)
        {
            await _customerService.SetDefaultAddressAsync(customerId, addressId, type);
            return Json(new { success = true });
        }

        // ========================
        // Orders Management
        // ========================
        public async Task<IActionResult> Orders(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            var orders = await _customerService.GetCustomerOrdersAsync(id);
            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customer.Id;

            return View(orders);
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _customerService.GetOrderByIdAsync(id);
            if (order == null || order.Id == 0)
                return NotFound();

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus status)
        {
            try
            {
                await _customerService.UpdateOrderStatusAsync(orderId, status);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Reports
        // ========================
        public async Task<IActionResult> Reports()
        {
            var totalCustomers = await _customerService.GetTotalCustomersCountAsync();
            var activeCustomers = await _customerService.GetActiveCustomersCountAsync();
            var totalRevenue = await _customerService.GetTotalRevenueAsync();
            var monthlyStats = await _customerService.GetCustomersByJoinMonthAsync(DateTime.Now.Year);
            var topCustomers = await _customerService.GetTopCustomersAsync(10);

            ViewBag.TotalCustomers = totalCustomers;
            ViewBag.ActiveCustomers = activeCustomers;
            ViewBag.InactiveCustomers = totalCustomers - activeCustomers;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.MonthlyStats = monthlyStats;
            ViewBag.TopCustomers = topCustomers;

            return View();
        }

        // ========================
        // Bulk Operations
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(int[] customerIds)
        {
            if (customerIds != null && customerIds.Any())
            {
                await _customerService.BulkDeleteAsync(customerIds);
                TempData["Success"] = $"{customerIds.Length} customers deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateStatus(int[] customerIds, bool isActive)
        {
            if (customerIds != null && customerIds.Any())
            {
                await _customerService.BulkUpdateStatusAsync(customerIds, isActive);
                TempData["Success"] = $"{customerIds.Length} customers updated successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================
        // AJAX Actions
        // ========================
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer != null && customer.Id != 0)
            {
                customer.IsActive = !customer.IsActive;
                await _customerService.UpdateAsync(customer);
                return Json(new { success = true, isActive = customer.IsActive });
            }
            return Json(new { success = false });
        }

        // ========================
        // Export
        // ========================
        [HttpPost]
        public async Task<IActionResult> Export()
        {
            var excelData = await _customerService.ExportCustomersToExcelAsync();
            return File(excelData, "text/csv", $"Customers_{DateTime.Now:yyyyMMdd}.csv");
        }
    }
}