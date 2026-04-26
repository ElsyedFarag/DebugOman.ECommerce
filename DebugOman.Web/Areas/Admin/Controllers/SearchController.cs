using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Dashboard;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Web.Areas.Admin.Controllers
{

    [Area("Admin")]
    public class SearchController : Controller
    {
        private readonly IRepository<Product> _productRepo;
        private readonly IRepository<Order> _orderRepo;
        private readonly IRepository<Invoice> _invoiceRepo;
        private readonly IRepository<Customer> _customerRepo;
        private readonly IRepository<Employee> _employeeRepo;
        private readonly IRepository<Quotation> _quotationRepo;
        private readonly IRepository<PurchaseOrder> _purchaseOrderRepo;
        private readonly IRepository<Supplier> _supplierRepo;
        private readonly IRepository<Brand> _brandRepo;
        private readonly IRepository<Category> _categoryRepo;

        public SearchController(
            IRepository<Product> productRepo,
            IRepository<Order> orderRepo,
            IRepository<Invoice> invoiceRepo,
            IRepository<Customer> customerRepo,
            IRepository<Employee> employeeRepo,
            IRepository<Quotation> quotationRepo,
            IRepository<PurchaseOrder> purchaseOrderRepo,
            IRepository<Supplier> supplierRepo,
            IRepository<Brand> brandRepo,
            IRepository<Category> categoryRepo)
        {
            _productRepo = productRepo;
            _orderRepo = orderRepo;
            _invoiceRepo = invoiceRepo;
            _customerRepo = customerRepo;
            _employeeRepo = employeeRepo;
            _quotationRepo = quotationRepo;
            _purchaseOrderRepo = purchaseOrderRepo;
            _supplierRepo = supplierRepo;
            _brandRepo = brandRepo;
            _categoryRepo = categoryRepo;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            {
                return View(new SearchResultViewModel { Query = q });
            }

            var result = new SearchResultViewModel { Query = q };
            var searchTerm = q.ToLower().Trim();

            // 1. البحث في المنتجات (Products)
            var products = await _productRepo.GetAllAsync(
                predicate: p => p.Name.ToLower().Contains(searchTerm) ||
                               p.Sku.ToLower().Contains(searchTerm),
                include: query => query.Include(p => p.Brand).Include(p => p.Category),
                asNoTracking: true
            );

            result.Products = products.Take(5).Select(p => new SearchResultItem
            {
                Id = p.Id,
                Title = p.Name,
                Subtitle = $"SKU: {p.Sku} | السعر: {p.Price} ر.ع | {(p.Brand?.Name ?? "بدون ماركة")}",
                Url = Url.Action("Edit", "Products", new { area = "Admin", id = p.Id }),
                Icon = "bi-box-seam",
                Badge = p.Price.ToString("F2"),
                BadgeClass = "primary"
            }).ToList();

            // 2. البحث في الطلبات (Orders)
            var orders = await _orderRepo.GetAllAsync(
                predicate: o => o.OrderNumber.ToLower().Contains(searchTerm) ||
                               (o.CustomerId != null && o.Customer != null &&
                                (o.Customer.FirstName + " " + o.Customer.LastName).ToLower().Contains(searchTerm)),
                include: query => query.Include(o => o.Customer),
                asNoTracking: true
            );

            result.Orders = orders.Take(5).Select(o => new SearchResultItem
            {
                Id = o.Id,
                Title = $"طلب #{o.OrderNumber}",
                Subtitle = $"العميل: {o.Customer?.FirstName} {o.Customer?.LastName} | {o.Status} | {o.OrderDate:yyyy/MM/dd}",
                Url = Url.Action("Details", "Orders", new { area = "Admin", id = o.Id }),
                Icon = "bi-bag",
                Badge = o.Status.ToString(),
                BadgeClass = o.Status.ToString() == "Delivered" ? "success" : "warning"
            }).ToList();

            // 3. البحث في الفواتير (Invoices)
            var invoices = await _invoiceRepo.GetAllAsync(
                predicate: i => i.InvoiceNumber.ToLower().Contains(searchTerm) ||
                               (i.CustomerId != null && i.Customer != null &&
                                (i.Customer.FirstName + " " + i.Customer.LastName).ToLower().Contains(searchTerm)),
                include: query => query.Include(i => i.Customer),
                asNoTracking: true
            );

            result.Invoices = invoices.Take(5).Select(i => new SearchResultItem
            {
                Id = i.Id,
                Title = $"فاتورة #{i.InvoiceNumber}",
                Subtitle = $"العميل: {i.Customer?.FirstName} {i.Customer?.LastName} | المبلغ: {i.TotalAmount} ر.ع | {i.InvoiceDate:yyyy/MM/dd}",
                Url = Url.Action("Details", "Invoices", new { area = "Admin", id = i.Id }),
                Icon = "bi-receipt",
                Badge = i.TotalAmount.ToString("F2"),
                BadgeClass = "info"
            }).ToList();

            // 4. البحث في العملاء (Customers)
            var customers = await _customerRepo.GetAllAsync(
                predicate: c => (c.FirstName + " " + c.LastName).ToLower().Contains(searchTerm) ||
                               c.PhoneNumber.ToLower().Contains(searchTerm) ||
                               (c.Email != null && c.Email.ToLower().Contains(searchTerm)),
                asNoTracking: true
            );

            result.Customers = customers.Take(5).Select(c => new SearchResultItem
            {
                Id = c.Id,
                Title = $"{c.FirstName} {c.LastName}",
                Subtitle = $"هاتف: {c.PhoneNumber} | بريد: {c.Email ?? "لا يوجد"} | طلبات: {c.TotalOrders}",
                Url = Url.Action("Details", "Customers", new { area = "Admin", id = c.Id }),
                Icon = "bi-person",
                Badge = c.TotalOrders.ToString(),
                BadgeClass = "secondary"
            }).ToList();

            // 5. البحث في الموظفين (Employees)
            var employees = await _employeeRepo.GetAllAsync(
                predicate: e => (e.FirstName + " " + e.LastName).ToLower().Contains(searchTerm) ||
                               e.EmployeeCode.ToLower().Contains(searchTerm) ||
                               (e.PhoneNumber != null && e.PhoneNumber.Contains(searchTerm)),
                asNoTracking: true
            );

            result.Employees = employees.Take(5).Select(e => new SearchResultItem
            {
                Id = e.Id,
                Title = $"{e.FirstName} {e.LastName}",
                Subtitle = $"كود: {e.EmployeeCode} | {e.Position} | {e.Department}",
                Url = Url.Action("Edit", "Employees", new { area = "Admin", id = e.Id }),
                Icon = "bi-person-badge",
                Badge = e.Position ?? "موظف",
                BadgeClass = "primary"
            }).ToList();

            // 6. البحث في عروض الأسعار (Quotations)
            var quotations = await _quotationRepo.GetAllAsync(
                predicate: q => q.QuotationNumber.ToLower().Contains(searchTerm) ||
                               (q.CustomerId != null && q.Customer != null &&
                                (q.Customer.FirstName + " " + q.Customer.LastName).ToLower().Contains(searchTerm)),
                include: query => query.Include(q => q.Customer),
                asNoTracking: true
            );

            result.Quotations = quotations.Take(5).Select(q => new SearchResultItem
            {
                Id = q.Id,
                Title = $"عرض سعر #{q.QuotationNumber}",
                Subtitle = $"العميل: {q.Customer?.FirstName} {q.Customer?.LastName} | المبلغ: {q.TotalAmount} ر.ع",
                Url = Url.Action("Details", "Quotations", new { area = "Admin", id = q.Id }),
                Icon = "bi-file-text",
                Badge = q.Status.ToString(),
                BadgeClass = "warning"
            }).ToList();

            // 7. البحث في أوامر الشراء (PurchaseOrders)
            var purchaseOrders = await _purchaseOrderRepo.GetAllAsync(
                predicate: po => po.PONumber.ToLower().Contains(searchTerm) ||
                                (po.SupplierId != null && po.Supplier != null &&
                                 po.Supplier.Name.ToLower().Contains(searchTerm)),
                include: query => query.Include(po => po.Supplier),
                asNoTracking: true
            );

            result.PurchaseOrders = purchaseOrders.Take(5).Select(po => new SearchResultItem
            {
                Id = po.Id,
                Title = $"أمر شراء #{po.PONumber}",
                Subtitle = $"المورد: {po.Supplier?.Name} | المبلغ: {po.TotalAmount} ر.ع",
                Url = Url.Action("Details", "PurchaseOrders", new { area = "Admin", id = po.Id }),
                Icon = "bi-cart-check",
                Badge = po.Status.ToString(),
                BadgeClass = "info"
            }).ToList();

            // 8. البحث في الموردين (Suppliers)
            var suppliers = await _supplierRepo.GetAllAsync(
                predicate: s => s.Name.ToLower().Contains(searchTerm) ||
                               (s.Email != null && s.Email.ToLower().Contains(searchTerm)) ||
                               (s.Phone != null && s.Phone.Contains(searchTerm)),
                asNoTracking: true
            );

            result.Suppliers = suppliers.Take(5).Select(s => new SearchResultItem
            {
                Id = s.Id,
                Title = s.Name,
                Subtitle = $"هاتف: {s.Phone} | بريد: {s.Email} | التقييم: {s.Rating}",
                Url = Url.Action("Edit", "Suppliers", new { area = "Admin", id = s.Id }),
                Icon = "bi-building",
                Badge = s.Rating.ToString(),
                BadgeClass = "success"
            }).ToList();

            // 9. البحث في الماركات (Brands)
            var brands = await _brandRepo.GetAllAsync(
                predicate: b => b.Name.ToLower().Contains(searchTerm),
                asNoTracking: true
            );

            result.Brands = brands.Take(5).Select(b => new SearchResultItem
            {
                Id = b.Id,
                Title = b.Name,
                Subtitle = b.Description?.Length > 50 ? b.Description.Substring(0, 50) + "..." : b.Description,
                Url = Url.Action("Edit", "Brands", new { area = "Admin", id = b.Id }),
                Icon = "bi-building",
                Badge = b.IsActive ? "نشط" : "غير نشط",
                BadgeClass = b.IsActive ? "success" : "danger"
            }).ToList();

            // 10. البحث في التصنيفات (Categories)
            var categories = await _categoryRepo.GetAllAsync(
                predicate: c => c.Name.ToLower().Contains(searchTerm),
                asNoTracking: true
            );

            result.Categories = categories.Take(5).Select(c => new SearchResultItem
            {
                Id = c.Id,
                Title = c.Name,
                Subtitle = c.Description?.Length > 50 ? c.Description.Substring(0, 50) + "..." : c.Description,
                Url = Url.Action("Edit", "Categories", new { area = "Admin", id = c.Id }),
                Icon = "bi-collection",
                Badge = c.ParentCategoryId.HasValue ? "فرعي" : "رئيسي",
                BadgeClass = "secondary"
            }).ToList();

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> QuickSearch(string q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
                return Json(new { success = false, results = new List<object>() });

            var results = new List<object>();
            var searchTerm = q.ToLower().Trim();

            // منتجات
            var products = await _productRepo.GetAllAsync(
                predicate: p => p.Name.ToLower().Contains(searchTerm) || p.Sku.ToLower().Contains(searchTerm),
                asNoTracking: true
            );

            foreach (var p in products.Take(3))
            {
                results.Add(new
                {
                    id = p.Id,
                    title = p.Name,
                    subtitle = $"درهم {p.Price} | SKU: {p.Sku}",
                    url = Url.Action("Edit", "Products", new { area = "Admin", id = p.Id }),
                    type = "product",
                    icon = "bi-box-seam"
                });
            }

            // طلبات
            var orders = await _orderRepo.GetAllAsync(
                predicate: o => o.OrderNumber.ToLower().Contains(searchTerm),
                asNoTracking: true
            );

            foreach (var o in orders.Take(3))
            {
                results.Add(new
                {
                    id = o.Id,
                    title = $"طلب #{o.OrderNumber}",
                    subtitle = $"المبلغ: {o.TotalAmount} ر.ع | {o.Status}",
                    url = Url.Action("Details", "Orders", new { area = "Admin", id = o.Id }),
                    type = "order",
                    icon = "bi-bag"
                });
            }

            // عملاء
            var customers = await _customerRepo.GetAllAsync(
                predicate: c => (c.FirstName + " " + c.LastName).ToLower().Contains(searchTerm) ||
                               (c.PhoneNumber != null && c.PhoneNumber.Contains(searchTerm)),
                asNoTracking: true
            );

            foreach (var c in customers.Take(3))
            {
                results.Add(new
                {
                    id = c.Id,
                    title = $"{c.FirstName} {c.LastName}",
                    subtitle = $"هاتف: {c.PhoneNumber}",
                    url = Url.Action("Details", "Customers", new { area = "Admin", id = c.Id }),
                    type = "customer",
                    icon = "bi-person"
                });
            }

            return Json(new { success = true, results });
        }
    }
}
