using DebugOman.Application.Hubs;
using DebugOman.Infrastructure.Persistence;
using DebugOman.Web.Logging;
using DebugOman.Web.Middleware;

namespace DebugOman.Web;

public static class WebApplicationExtensions
{
    public static WebApplication UseWebPipeline(this WebApplication app)
    {
        app.UseGlobalExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.UseMigrationsEndPoint();
        }
        else
        {
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.MapFallbackToFile("/iot-robotics-hub/index.html");
        app.UseRequestLocalization();
        app.UseRouting();
        app.UseStructuredRequestLogging();
        app.UseCors("AllowReactApp");
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHub<NotificationHub>("/notificationHub");
        app.InitializeDatabase();
        app.MapWebEndpoints();

        return app;
    }

    private static void InitializeDatabase(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        try
        {
            var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
            initializer.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An error occurred while initializing the database.");
        }
    }

    private static void MapWebEndpoints(this WebApplication app)
    {
        app.MapControllerRoute(
            name: "areas",
            pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapControllers();
        app.MapRazorPages();

        if (app.Environment.IsDevelopment())
        {
            app.MapGet("/api/_diagnostics/unhandled-exception", () =>
            {
                throw new InvalidOperationException("Diagnostic unhandled exception for middleware verification.");
            });
        }
    }
}
