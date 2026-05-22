using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class CustomersController(
        ICustomerService customerService,
        ILogger<CustomersController> logger) : Controller
    {

        // Helper methods to get current user info
        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        private string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }

        // ========================
        // Index / List
        // ========================
        public async Task<IActionResult> Index(string searchTerm, string statusFilter, string verifiedFilter)
        {
            try
            {
                var viewModel = await customerService.GetAllCustomersAsync(searchTerm, statusFilter, verifiedFilter);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.StatusFilter = statusFilter;
                ViewBag.VerifiedFilter = verifiedFilter;

                return View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading customers index");
                TempData["Error"] = "An error occurred while loading customers list.";
                return View(new CustomersListViewModel());
            }
        }

        // ========================
        // Details
        // ========================
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var customer = await customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null)
                {
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error viewing customer details for ID {CustomerId}", id);
                TempData["Error"] = "An error occurred while loading customer details.";
                return RedirectToAction(nameof(Index));
            }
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
        public async Task<IActionResult> Create(CreateCustomerViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                return View(model);
            }

            try
            {
                model.CreatedBy = GetCurrentUserName();
                var customerId = await customerService.CreateCustomerAsync(model);

                var newCustomer = await customerService.GetCustomerDetailsByIdAsync(customerId);

                TempData["Success"] = $"Customer '{model.FirstName} {model.LastName}' created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating customer");
                TempData["Error"] = $"Failed to create customer: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // ========================
        // Edit
        // ========================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var customer = await customerService.GetCustomerForEditByIdAsync(id);
                if (customer == null)
                {
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading edit form for customer ID {CustomerId}", id);
                TempData["Error"] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditCustomerViewModel model)
        {
            if (id != model.Id)
            {
                TempData["Error"] = "ID mismatch occurred.";
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the errors in the form.";
                return View(model);
            }

            try
            {
                var oldCustomer = await customerService.GetCustomerDetailsByIdAsync(id);
                if (oldCustomer == null)
                {
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                model.UpdatedBy = GetCurrentUserName();
                await customerService.UpdateCustomerAsync(model);

                var newCustomer = await customerService.GetCustomerDetailsByIdAsync(id);

                TempData["Success"] = $"Customer '{model.FullName}' updated successfully!";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating customer {CustomerId}", id);
                TempData["Error"] = $"Failed to update customer: {ex.Message}";
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // ========================
        // Delete
        // ========================
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var customer = await customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null)
                {
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading delete confirmation for customer ID {CustomerId}", id);
                TempData["Error"] = "An error occurred while loading delete confirmation.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var customer = await customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null)
                {
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }


                await customerService.SoftDeleteCustomerAsync(id);
                TempData["Success"] = $"Customer '{customer.FullName}' deleted successfully!";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting customer {CustomerId}", id);
                TempData["Error"] = $"Failed to delete customer: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ========================
        // Address Management
        // ========================
        public async Task<IActionResult> Addresses(int id)
        {
            try
            {
                var customer = await customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null || customer.Id == 0)
                    return NotFound();

                var addresses = await customerService.GetCustomerAddressesAsync(id);

                ViewBag.CustomerName = customer.FullName;
                ViewBag.CustomerId = customer.Id;

                return View(addresses);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading addresses for customer {CustomerId}", id);
                TempData["Error"] = "An error occurred while loading addresses.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> AddAddress(int customerId)
        {
            var customer = await customerService.GetCustomerDetailsByIdAsync(customerId);
            if (customer == null)
                return NotFound();

            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customerId;
            ViewBag.AddressTypes = await customerService.GetAddressTypeSelectList();

            return View(new AddCustomerAddressViewModel { CustomerId = customerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress(AddCustomerAddressViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.AddressTypes = await customerService.GetAddressTypeSelectList();
                ViewBag.CustomerId = model.CustomerId;

                var customer = await customerService.GetCustomerDetailsByIdAsync(model.CustomerId);
                ViewBag.CustomerName = customer?.FullName;
                return View(model);
            }

            try
            {
                await customerService.AddAddressToCustomerAsync(model);
                TempData["Success"] = "Address added successfully!";
                return RedirectToAction(nameof(Addresses), new { id = model.CustomerId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.AddressTypes = await customerService.GetAddressTypeSelectList();
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditAddress(int id, int customerId)
        {
            var address = await customerService.GetAddressForEditByIdAsync(id, customerId);
            if (address == null)
                return NotFound();

            ViewBag.AddressTypes = await customerService.GetAddressTypeSelectList(address.Type);
            return View(address);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAddress(int id, UpdateCustomerAddressViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.AddressTypes = await customerService.GetAddressTypeSelectList(model.Type);
                return View(model);
            }

            try
            {
                var result = await customerService.UpdateCustomerAddressAsync(model);
                TempData["Success"] = "Address updated successfully!";
                return RedirectToAction(nameof(Addresses), new { id = result.CustomerId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.AddressTypes = await customerService.GetAddressTypeSelectList(model.Type);
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAddress(int id)
        {
            try
            {
                await customerService.DeleteCustomerAddressAsync(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting address {AddressId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SetDefaultAddress(int customerId, int addressId, int addressType)
        {
            try
            {
                await customerService.SetDefaultAddressForCustomerAsync(customerId, addressId, (Domain.Enums.AddressType)addressType);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error setting default address");
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Orders Management
        // ========================
        public async Task<IActionResult> Orders(int id)
        {
            var customer = await customerService.GetCustomerDetailsByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            var orders = await customerService.GetCustomerOrdersAsync(id);
            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customer.Id;
            return View(orders);
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            if (id <= 0)
                return BadRequest();

            var order = await customerService.GetCustomerOrderDetailsByIdAsync(id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, int status)
        {
            try
            {
                await customerService.UpdateCustomerOrderStatusAsync(orderId, (Domain.Enums.OrderStatus)status);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating order status {OrderId}", orderId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Reports
        // ========================
        public async Task<IActionResult> Reports()
        {
            var reportsData = await customerService.GetCustomerReportsDataAsync();
            return View(reportsData);
        }
        // GET: Admin/Customers/ExportReport
        public async Task<IActionResult> ExportReport(DateTime? dateFrom, DateTime? dateTo)
        {
            try
            {
                var reportData = await customerService.GetCustomerReportsDataAsync(dateFrom, dateTo);

                // Build CSV
                var csv = new StringBuilder();
                csv.AppendLine("Report Type,Customer Report");
                csv.AppendLine($"Generated Date,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                csv.AppendLine($"Date Range,{dateFrom?.ToString("yyyy-MM-dd") ?? "All"} to {dateTo?.ToString("yyyy-MM-dd") ?? "All"}");
                csv.AppendLine();
                csv.AppendLine("Summary Statistics");
                csv.AppendLine($"Total Customers,{reportData.TotalCustomers}");
                csv.AppendLine($"Active Customers,{reportData.ActiveCustomers}");
                csv.AppendLine($"Inactive Customers,{reportData.InactiveCustomers}");
                csv.AppendLine($"Verified Customers,{reportData.VerifiedCustomers}");
                csv.AppendLine($"Unverified Customers,{reportData.UnverifiedCustomers}");
                csv.AppendLine($"Total Revenue,{reportData.TotalRevenue:C}");
                csv.AppendLine($"Average Revenue per Customer,{reportData.AverageRevenuePerCustomer:C}");
                csv.AppendLine($"Revenue Growth,{reportData.RevenueGrowth:F2}%");
                csv.AppendLine();
                csv.AppendLine("Top Customers");
                csv.AppendLine("Customer Name,Total Spent");

                foreach (var customer in reportData.TopCustomers)
                {
                    csv.AppendLine($"\"{customer.Key}\",{customer.Value}");
                }

                var fileName = $"Customer_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting customer report");
                TempData["Error"] = "Failed to export report";
                return RedirectToAction(nameof(Reports));
            }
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
                await customerService.BulkDeleteCustomersAsync(customerIds);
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
                await customerService.BulkUpdateCustomerStatusAsync(customerIds, isActive);
                TempData["Success"] = $"{customerIds.Length} customers updated successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (id <= 0)
                return Json(new { success = false, message = "Invalid customer id" });

            try
            {
                var result = await customerService.ToggleCustomerStatusAsync(id);
                return Json(new
                {
                    success = result,
                    message = result ? "Status updated successfully" : "Customer not found or could not be updated"
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error toggling customer status {CustomerId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ========================
        // Export
        // ========================
        [HttpPost]
        public async Task<IActionResult> Export(string format = "CSV")
        {
            try
            {
                var csvData = await customerService.ExportCustomersToCsvAsync();
                TempData["Success"] = "Customers exported successfully!";
                return File(Encoding.UTF8.GetBytes(csvData), "text/csv", $"customers_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error exporting customers");
                return Json(new { success = false, message = $"Error exporting customers: {ex.Message}" });
            }
        }
    }
}