using DebugOman.Application.Interfaces;
using DebugOman.Application.Mappings;
using DebugOman.Application.Services;
using DebugOman.Infrastructure.Services;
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
            services.AddScoped<IProductImageService, ProductImageService>();
            services.AddScoped<IProductRatingService, ProductRatingService>();
            services.AddScoped<IProductVariantService, ProductVariantService>();
            services.AddScoped<IProductTagService, ProductTagService>();
            services.AddScoped<IProductPricingService, ProductPricingService>();

            services.AddScoped<ISupplierService, SupplierService>();
            services.AddScoped<IProductSupplierService, ProductSupplierService>();
            services.AddScoped<IDeliveryNoteService, DeliveryNoteService>();
            services.AddScoped<ICreditNoteService, CreditNoteService>();

            services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
            services.AddScoped<IPurchaseReturnService, PurchaseReturnService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IInvoiceService, InvoiceService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IPaymentMethodService, PaymentMethodService>();
            services.AddScoped<IQuotationService, QuotationService>();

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
            services.AddScoped<IAuditLogService, AuditLogService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IPaymentMethodService, PaymentMethodService>();
            services.AddScoped<IProductFeatureService, ProductFeatureService>();

            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<ICacheService, CacheService>();


            return services;
        }
    }
}
