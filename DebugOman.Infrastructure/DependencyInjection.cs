using DebugOman.Application.Interfaces;
using DebugOman.Infrastructure.BackgroundJobs;
using DebugOman.Infrastructure.Data;
using DebugOman.Infrastructure.EmailServices;
using DebugOman.Infrastructure.Repositories;
using DebugOman.Infrastructure.Services;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.DependencyInjection;
namespace DebugOman.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();


            services.AddScoped<IEmailSender, EmailSender>();
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<DatabaseInitializer>();


            services.AddHostedService<ExpiredReservationsCleanupService>();


            return services;
        }
    }
}
