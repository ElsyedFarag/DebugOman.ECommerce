using DebugOman.Application.Interfaces;
using DebugOman.Application.Mappings;
using DebugOman.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DebugOman.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => cfg.AddProfile<ProductMappingProfile>());

            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IBrandService, BrandService>();
            services.AddScoped<IProductCoreService, ProductCoreService>();
            services.AddScoped<IInventoryService, InventoryService>();
            services.AddScoped<IInventoryNotificationService, InventoryNotificationService>();
            services.AddScoped<IProductImageService, ProductImageService>();
            services.AddScoped<IProductRatingService, ProductRatingService>();
            services.AddScoped<IProductVariantService, ProductVariantService>();
            services.AddScoped<IProductTagService, ProductTagService>();
            services.AddScoped<IProductPricingService, ProductPricingService>();

            services.AddScoped<ISupplierService, SupplierService>();
            services.AddScoped<IProductSupplierService, ProductSupplierService>();

            services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
            services.AddScoped<IPurchaseReturnService, PurchaseReturnService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IOrderNotificationService, OrderNotificationService>();
            services.AddScoped<IQuotationService, QuotationService>();
            services.AddScoped<IInvoiceService, InvoiceService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IPaymentMethodService, PaymentMethodService>();

            services.AddScoped<ICustomerService, CustomerService>();

            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IEmployeeService, EmployeeService>();
            services.AddScoped<IEmployeeAttendanceService, EmployeeAttendanceService>();
            services.AddScoped<IEmployeeCommissionService, EmployeeCommissionService>();
            services.AddScoped<IEmployeeBonusService, EmployeeBonusService>();
            services.AddScoped<IEmployeeDeductionService, EmployeeDeductionService>();
            services.AddScoped<IEmployeeSalaryService, EmployeeSalaryService>();
            services.AddScoped<IHeroSlideService, HeroSlideService>();
            services.AddScoped<IBannerService, BannerService>();

            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IProductFeatureService, ProductFeatureService>();

            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<ICacheService, CacheService>();
            services.AddScoped<ISettingsService, SettingsService>();
            services.AddScoped<ICouponService, CouponService>();


            return services;
        }
    }
}
