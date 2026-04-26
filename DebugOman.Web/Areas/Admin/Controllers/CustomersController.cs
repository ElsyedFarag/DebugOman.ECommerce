using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class CustomersController : Controller
    {
        private readonly ICustomerService _customerService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<CustomersController> _logger;

        public CustomersController(
            ICustomerService customerService,
            IAuditLogService auditLogService,
            ILogger<CustomersController> logger)
        {
            _customerService = customerService;
            _auditLogService = auditLogService;
            _logger = logger;
        }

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
                var viewModel = await _customerService.GetAllCustomersAsync(searchTerm, statusFilter, verifiedFilter);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.StatusFilter = statusFilter;
                ViewBag.VerifiedFilter = verifiedFilter;

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Customer",
                    null
                );

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading customers index");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", null,
                    $"Failed to load customers list: {ex.Message}", null, null,
                    "Customers", "Index", false, ex.Message
                );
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
                var customer = await _customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", id.ToString(),
                        $"Customer with ID {id} not found", null, null,
                        "Customers", "Details", false, "Customer not found"
                    );
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                await _auditLogService.LogViewAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Customer",
                    id.ToString()
                );

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing customer details for ID {CustomerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", id.ToString(),
                    $"Failed to load customer details: {ex.Message}", null, null,
                    "Customers", "Details", false, ex.Message
                );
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
                var customerId = await _customerService.CreateCustomerAsync(model);

                var newCustomer = await _customerService.GetCustomerDetailsByIdAsync(customerId);
                await _auditLogService.LogCreateAsync(
                    newCustomer,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Customer",
                    customerId.ToString()
                );

                TempData["Success"] = $"Customer '{model.FirstName} {model.LastName}' created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating customer");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Create", "Customer", null,
                    $"Failed to create customer: {ex.Message}",
                    JsonSerializer.Serialize(model), null,
                    "Customers", "Create", false, ex.Message
                );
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
                var customer = await _customerService.GetCustomerForEditByIdAsync(id);
                if (customer == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", id.ToString(),
                        $"Attempted to edit non-existent customer with ID {id}", null, null,
                        "Customers", "Edit", false, "Customer not found"
                    );
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for customer ID {CustomerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", id.ToString(),
                    $"Failed to load edit form: {ex.Message}", null, null,
                    "Customers", "Edit", false, ex.Message
                );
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
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Customer", id.ToString(),
                    $"ID mismatch: URL ID ({id}) != Model ID ({model.Id})", null, null,
                    "Customers", "Edit", false, "ID mismatch"
                );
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
                var oldCustomer = await _customerService.GetCustomerDetailsByIdAsync(id);
                if (oldCustomer == null)
                {
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                model.UpdatedBy = GetCurrentUserName();
                await _customerService.UpdateCustomerAsync(model);

                var newCustomer = await _customerService.GetCustomerDetailsByIdAsync(id);
                await _auditLogService.LogUpdateAsync(
                    oldCustomer,
                    newCustomer,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Customer",
                    id.ToString()
                );

                TempData["Success"] = $"Customer '{model.FullName}' updated successfully!";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating customer {CustomerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Update", "Customer", id.ToString(),
                    $"Failed to update customer: {ex.Message}",
                    JsonSerializer.Serialize(model), null,
                    "Customers", "Edit", false, ex.Message
                );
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
                var customer = await _customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", id.ToString(),
                        $"Attempted to delete non-existent customer with ID {id}", null, null,
                        "Customers", "Delete", false, "Customer not found"
                    );
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return NotFound();
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for customer ID {CustomerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "View", "Customer", id.ToString(),
                    $"Failed to load delete confirmation: {ex.Message}", null, null,
                    "Customers", "Delete", false, ex.Message
                );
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
                var customer = await _customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null)
                {
                    await _auditLogService.LogAsync(
                        GetCurrentUserId(), GetCurrentUserName(), "Delete", "Customer", id.ToString(),
                        $"Attempted to delete non-existent customer with ID {id}", null, null,
                        "Customers", "DeleteConfirmed", false, "Customer not found"
                    );
                    TempData["Error"] = $"Customer with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _auditLogService.LogDeleteAsync(
                    customer,
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Customer",
                    id.ToString()
                );

                await _customerService.SoftDeleteCustomerAsync(id);
                TempData["Success"] = $"Customer '{customer.FullName}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting customer {CustomerId}", id);
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Delete", "Customer", id.ToString(),
                    $"Failed to delete customer: {ex.Message}", null, null,
                    "Customers", "DeleteConfirmed", false, ex.Message
                );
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
                var customer = await _customerService.GetCustomerDetailsByIdAsync(id);
                if (customer == null || customer.Id == 0)
                    return NotFound();

                var addresses = await _customerService.GetCustomerAddressesAsync(id);

                ViewBag.CustomerName = customer.FullName;
                ViewBag.CustomerId = customer.Id;

                return View(addresses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading addresses for customer {CustomerId}", id);
                TempData["Error"] = "An error occurred while loading addresses.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> AddAddress(int customerId)
        {
            var customer = await _customerService.GetCustomerDetailsByIdAsync(customerId);
            if (customer == null)
                return NotFound();

            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customerId;
            ViewBag.AddressTypes = await _customerService.GetAddressTypeSelectList();

            return View(new AddCustomerAddressViewModel { CustomerId = customerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress(AddCustomerAddressViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.AddressTypes = await _customerService.GetAddressTypeSelectList();
                ViewBag.CustomerId = model.CustomerId;

                var customer = await _customerService.GetCustomerDetailsByIdAsync(model.CustomerId);
                ViewBag.CustomerName = customer?.FullName;
                return View(model);
            }

            try
            {
                await _customerService.AddAddressToCustomerAsync(model);
                TempData["Success"] = "Address added successfully!";
                return RedirectToAction(nameof(Addresses), new { id = model.CustomerId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.AddressTypes = await _customerService.GetAddressTypeSelectList();
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditAddress(int id, int customerId)
        {
            var address = await _customerService.GetAddressForEditByIdAsync(id, customerId);
            if (address == null)
                return NotFound();

            ViewBag.AddressTypes = await _customerService.GetAddressTypeSelectList(address.Type);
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
                ViewBag.AddressTypes = await _customerService.GetAddressTypeSelectList(model.Type);
                return View(model);
            }

            try
            {
                var result = await _customerService.UpdateCustomerAddressAsync(model);
                TempData["Success"] = "Address updated successfully!";
                return RedirectToAction(nameof(Addresses), new { id = result.CustomerId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.AddressTypes = await _customerService.GetAddressTypeSelectList(model.Type);
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAddress(int id)
        {
            try
            {
                await _customerService.DeleteCustomerAddressAsync(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting address {AddressId}", id);
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SetDefaultAddress(int customerId, int addressId, int addressType)
        {
            try
            {
                await _customerService.SetDefaultAddressForCustomerAsync(customerId, addressId, (Domain.Enums.AddressType)addressType);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting default address");
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Orders Management
        // ========================
        public async Task<IActionResult> Orders(int id)
        {
            var customer = await _customerService.GetCustomerDetailsByIdAsync(id);
            if (customer == null || customer.Id == 0)
                return NotFound();

            var orders = await _customerService.GetCustomerOrdersAsync(id);
            ViewBag.CustomerName = customer.FullName;
            ViewBag.CustomerId = customer.Id;
            return View(orders);
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            if (id <= 0)
                return BadRequest();

            var order = await _customerService.GetCustomerOrderDetailsByIdAsync(id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, int status)
        {
            try
            {
                await _customerService.UpdateCustomerOrderStatusAsync(orderId, (Domain.Enums.OrderStatus)status);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order status {OrderId}", orderId);
                return Json(new { success = false, error = ex.Message });
            }
        }

        // ========================
        // Reports
        // ========================
        public async Task<IActionResult> Reports()
        {
            var reportsData = await _customerService.GetCustomerReportsDataAsync();
            return View(reportsData);
        }
        // GET: Admin/Customers/ExportReport
        public async Task<IActionResult> ExportReport(DateTime? dateFrom, DateTime? dateTo)
        {
            try
            {
                var reportData = await _customerService.GetCustomerReportsDataAsync(dateFrom, dateTo);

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
                _logger.LogError(ex, "Error exporting customer report");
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
                await _customerService.BulkDeleteCustomersAsync(customerIds);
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
                await _customerService.BulkUpdateCustomerStatusAsync(customerIds, isActive);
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
                var result = await _customerService.ToggleCustomerStatusAsync(id);
                return Json(new
                {
                    success = result,
                    message = result ? "Status updated successfully" : "Customer not found or could not be updated"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling customer status {CustomerId}", id);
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
                await _auditLogService.LogExportAsync(
                    GetCurrentUserId(),
                    GetCurrentUserName(),
                    "Customer",
                    format
                );

                var csvData = await _customerService.ExportCustomersToCsvAsync();
                TempData["Success"] = "Customers exported successfully!";
                return File(Encoding.UTF8.GetBytes(csvData), "text/csv", $"customers_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting customers");
                await _auditLogService.LogAsync(
                    GetCurrentUserId(), GetCurrentUserName(), "Export", "Customer", null,
                    $"Failed to export customers: {ex.Message}", null, null,
                    "Customers", "Export", false, ex.Message
                );
                return Json(new { success = false, message = $"Error exporting customers: {ex.Message}" });
            }
        }
    }
}