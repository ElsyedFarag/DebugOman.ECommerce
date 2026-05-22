using DebugOman.Application.DTOs.Dashboard;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Dashboard;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;


namespace DebugOman.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<DashboardStatsDto> GetDashboardStatsAsync()
        {
            var now = DateTime.UtcNow;
            var startOfToday = now.Date;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);
            var startOfLastMonth = startOfMonth.AddMonths(-1);
            var endOfLastMonth = startOfMonth.AddDays(-1);

            // المنتجات
            var totalProducts = await _unitOfWork.Repository<Product>().CountAsync();
            var activeProducts = await _unitOfWork.Repository<Product>().CountAsync(p => p.IsActive && p.IsPublished);

            var outOfStockProducts = await _unitOfWork.Repository<Inventory>()
                .CountAsync(i => i.Quantity <= 0);

            // الطلبات
            var totalOrders = await _unitOfWork.Repository<Order>().CountAsync();
            var pendingOrders = await _unitOfWork.Repository<Order>().CountAsync(o => o.Status == OrderStatus.Pending);
            var completedOrders = await _unitOfWork.Repository<Order>().CountAsync(o => o.Status == OrderStatus.Completed);
            var cancelledOrders = await _unitOfWork.Repository<Order>().CountAsync(o => o.Status == OrderStatus.Cancelled);

            // الإيرادات
            var totalRevenue = await _unitOfWork.Repository<Order>().SumAsync(o => o.TotalAmount);
            var todayRevenue = await _unitOfWork.Repository<Order>()
                .Where(o => o.OrderDate >= startOfToday)
                .SumAsync(o => o.TotalAmount);

            var thisMonthRevenue = await _unitOfWork.Repository<Order>()
                .Where(o => o.OrderDate >= startOfMonth)
                .SumAsync(o => o.TotalAmount);

            var lastMonthRevenue = await _unitOfWork.Repository<Order>()
                .Where(o => o.OrderDate >= startOfLastMonth && o.OrderDate <= endOfLastMonth)
                .SumAsync(o => o.TotalAmount);

            var revenueGrowth = lastMonthRevenue > 0
                ? ((thisMonthRevenue - lastMonthRevenue) / lastMonthRevenue) * 100
                : 0;

            // العملاء
            var totalCustomers = await _unitOfWork.Repository<Customer>().CountAsync();
            var activeCustomers = await _unitOfWork.Repository<Customer>().CountAsync(c => c.IsActive && !c.IsDeleted);
            var newCustomersThisMonth = await _unitOfWork.Repository<Customer>()
                .CountAsync(c => c.CreatedAt >= startOfMonth);

            // الفواتير 
            var totalInvoices = await _unitOfWork.Repository<Invoice>().CountAsync();
            var unpaidInvoices = await _unitOfWork.Repository<Invoice>().CountAsync(i => i.PaymentStatus == PaymentStatus.Pending);
            var overdueInvoices = await _unitOfWork.Repository<Invoice>()
                .CountAsync(i => i.PaymentStatus == PaymentStatus.Pending && i.InvoiceDate < startOfMonth);

            // الموظفين
            var totalEmployees = await _unitOfWork.Repository<Employee>().CountAsync();
            var activeEmployees = await _unitOfWork.Repository<Employee>().CountAsync(e => e.IsActive);

            return new DashboardStatsDto
            {
                Products = new ProductStatsDto
                {
                    Total = totalProducts,
                    Active = activeProducts,
                    OutOfStock = outOfStockProducts,
                    ActivePercentage = totalProducts > 0 ? (activeProducts * 100m / totalProducts) : 0
                },
                Orders = new OrderStatsDto
                {
                    Total = totalOrders,
                    Pending = pendingOrders,
                    Completed = completedOrders,
                    Cancelled = cancelledOrders,
                    CompletionRate = totalOrders > 0 ? (completedOrders * 100m / totalOrders) : 0
                },
                Revenue = new RevenueStatsDto
                {
                    Total = totalRevenue,
                    Today = todayRevenue,
                    ThisMonth = thisMonthRevenue,
                    LastMonth = lastMonthRevenue,
                    GrowthPercentage = revenueGrowth
                },
                Customers = new CustomerStatsDto
                {
                    Total = totalCustomers,
                    Active = activeCustomers,
                    NewThisMonth = newCustomersThisMonth
                },
                Invoices = new InvoiceStatsDto
                {
                    Total = totalInvoices,
                    Unpaid = unpaidInvoices,
                    Overdue = overdueInvoices
                },
                Employees = new EmployeeStatsDto
                {
                    Total = totalEmployees,
                    Active = activeEmployees
                }
            };
        }

        public async Task<List<MonthlySalesDto>> GetMonthlySalesAsync(int months = 6)
        {
            var startDate = DateTime.UtcNow.AddMonths(-(months - 1));
            var startOfFirstMonth = new DateTime(startDate.Year, startDate.Month, 1);

            var sales = await _unitOfWork.Repository<Order>()
                .Query()
                .Where(o => o.OrderDate >= startOfFirstMonth && o.Status == OrderStatus.Completed)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new MonthlySalesDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    MonthName = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(g.Key.Month),
                    TotalSales = g.Sum(o => o.TotalAmount),
                    OrderCount = g.Count(),
                    AverageOrderValue = g.Average(o => o.TotalAmount)
                })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToListAsync();

            return sales;
        }

        public async Task<List<TopProductDto>> GetTopProductsAsync(int count = 5)
        {
            var topProducts = await _unitOfWork.Repository<OrderLine>()
                .Query()
                .Include(ol => ol.Product)
                .Where(ol => ol.Product != null && !ol.Product.IsDeleted)
                .GroupBy(ol => new { ol.ProductId, ol.ProductNameSnapshot })
                .Select(g => new TopProductDto
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductNameSnapshot ?? "Unknown",
                    TotalQuantitySold = g.Sum(ol => ol.Quantity),
                    TotalRevenue = g.Sum(ol => ol.TotalPrice)
                })
                .OrderByDescending(x => x.TotalQuantitySold)
                .Take(count)
                .ToListAsync();

            return topProducts;
        }

        public async Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 10)
        {
            var orders = await _unitOfWork.Repository<Order>()
                .Query()
                .Include(o => o.Customer)
                .Include(o => o.Cashier)
                .Where(o => !o.IsDeleted)
                .OrderByDescending(o => o.OrderDate)
                .Take(count)
                .Select(o => new RecentOrderDto
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    CustomerName = o.Customer != null ? o.Customer.FirstName + " " + o.Customer.LastName : "Walk-in Customer",
                    CashierName = o.Cashier != null ? o.Cashier.FirstName + " " + o.Cashier.LastName : null,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status.ToString(),
                    PaymentStatus = o.PaymentStatus.ToString(),
                    OrderDate = o.OrderDate
                })
                .ToListAsync();

            return orders;
        }

        public async Task<List<RecentCustomerDto>> GetRecentCustomersAsync(int count = 5)
        {
            return await _unitOfWork.Repository<Customer>()
                .Query()
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .Take(count)
                .Select(c => new RecentCustomerDto
                {
                    Id = c.Id,
                    Name = c.FirstName + " " + c.LastName,
                    Email = c.Email,
                    PhoneNumber = c.PhoneNumber,
                    TotalOrders = c.Orders.Count(), 
                    TotalSpent = c.TotalSpent,
                    JoinDate = c.CreatedAt,
                    LastLoginDate = c.LastLoginDate
                })
                .ToListAsync();
        }

        public async Task<InventoryAlertDto> GetInventoryAlertsAsync()
        {
            var lowStockProducts = await _unitOfWork.Repository<Inventory>()
                .Query()
                .Include(i => i.Product)
                .Where(i => i.Quantity <= i.MinimumStockThreshold && i.Quantity > 0)
                .Select(i => new LowStockProductDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    CurrentStock = i.Quantity,
                    MinimumThreshold = i.MinimumStockThreshold
                })
                .Take(10)
                .ToListAsync();

            var outOfStockProducts = await _unitOfWork.Repository<Inventory>()
                .Query()
                .Include(i => i.Product)
                .Where(i => i.Quantity <= 0)
                .Select(i => new LowStockProductDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    CurrentStock = i.Quantity,
                    MinimumThreshold = i.MinimumStockThreshold
                })
                .Take(10)
                .ToListAsync();

            return new InventoryAlertDto
            {
                LowStockCount = lowStockProducts.Count,
                OutOfStockCount = outOfStockProducts.Count,
                LowStockProducts = lowStockProducts,
                OutOfStockProducts = outOfStockProducts
            };
        }

        public async Task<List<RecentQuotationDto>> GetRecentQuotationsAsync(int count = 5)
        {
            return await _unitOfWork.Repository<Quotation>()
                .Query()
                .Include(q => q.Customer)
                .Where(q => !q.IsArchived)
                .OrderByDescending(q => q.QuotationDate)
                .Take(count)
                .Select(q => new RecentQuotationDto
                {
                    Id = q.Id,
                    QuotationNumber = q.QuotationNumber,
                    CustomerName = q.Customer != null
                        ? q.Customer.FirstName + " " + q.Customer.LastName
                        : "Unknown",
                    TotalAmount = q.TotalAmount,
                    Status = q.Status.ToString(),
                    QuotationDate = q.QuotationDate,
                    ValidUntil = q.ValidUntil,
                    DaysLeft = q.ValidUntil < DateTime.UtcNow
                        ? 0
                        : (int)(q.ValidUntil - DateTime.UtcNow).TotalDays
                })
                .ToListAsync();
        }

        public async Task<QuotationStatsDto> GetQuotationStatsAsync()
        {
            var now = DateTime.UtcNow;

            var total = await _unitOfWork.Repository<Quotation>().CountAsync(q => !q.IsArchived);
            var draft = await _unitOfWork.Repository<Quotation>().CountAsync(q => q.Status == QuotationStatus.Draft);
            var sent = await _unitOfWork.Repository<Quotation>().CountAsync(q => q.Status == QuotationStatus.Sent);
            var accepted = await _unitOfWork.Repository<Quotation>().CountAsync(q => q.Status == QuotationStatus.Accepted);
            var rejected = await _unitOfWork.Repository<Quotation>().CountAsync(q => q.Status == QuotationStatus.Rejected);
            var expiringSoon = await _unitOfWork.Repository<Quotation>().CountAsync(q =>
                !q.IsArchived &&
                (q.Status == QuotationStatus.Sent || q.Status == QuotationStatus.Approved) &&
                q.ValidUntil >= now &&
                q.ValidUntil <= now.AddDays(7));

            var totalValue = await _unitOfWork.Repository<Quotation>()
                .Where(q => !q.IsArchived)
                .SumAsync(q => q.TotalAmount);

            var conversionRate = total > 0 ? (accepted * 100m / total) : 0;

            return new QuotationStatsDto
            {
                Total = total,
                Draft = draft,
                Sent = sent,
                Accepted = accepted,
                Rejected = rejected,
                ExpiringSoon = expiringSoon,
                TotalValue = totalValue,
                ConversionRate = conversionRate
            };
        }
    }

}
