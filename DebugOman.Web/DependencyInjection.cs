using DebugOman.Application.Interfaces;
using DebugOman.Web.Services;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace DebugOman.Web;

public static class DependencyInjection
{
    public static IServiceCollection AddWeb(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddHttpClient();
        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy =>
            {
                policy.AuthenticationSchemes.Add(IdentityConstants.ApplicationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireRole("Admin");
            });

            options.AddPolicy("ApiOnly", policy =>
            {
                policy.AuthenticationSchemes.Add(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
            });
        });

        services.AddSignalR(options =>
        {
            options.EnableDetailedErrors = environment.IsDevelopment();
            options.MaximumReceiveMessageSize = 102400;
            options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
        });

        services.AddCors(options =>
        {
            options.AddPolicy("AllowReactApp", policy =>
            {
                policy
                    .WithOrigins(
                        "http://localhost:3000",
                        "https://localhost:3000",
                        "https://debug-dev.premiumasp.net")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        services.AddControllersWithViews();
        services.AddRazorPages();
        services.AddDatabaseDeveloperPageExceptionFilter();

        services.Configure<RequestLocalizationOptions>(options =>
        {
            var culture = new CultureInfo("en-OM");
            options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(culture);
            options.SupportedCultures = new[] { culture };
            options.SupportedUICultures = new[] { culture };
        });

        Environment.SetEnvironmentVariable("EPPlusLicenseContext", "NonCommercial");

        return services;
    }
}
