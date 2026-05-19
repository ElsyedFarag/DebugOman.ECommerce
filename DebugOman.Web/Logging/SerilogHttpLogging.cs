using Serilog;
using Serilog.Events;

namespace DebugOman.Web.Logging;

internal static class SerilogHttpLogging
{
    private static readonly string[] BusinessPathSegments =
    [
        "/order",
        "/orders",
        "/payment",
        "/payments",
        "/webhook",
        "/invoice",
        "/invoices"
    ];

    public static void UseStructuredRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (httpContext, _, ex) => ResolveLevel(httpContext, ex);
            options.EnrichDiagnosticContext = Enrich;
        });
    }

    private static LogEventLevel ResolveLevel(HttpContext httpContext, Exception? ex)
    {
        if (ex != null)
            return LogEventLevel.Error;

        if (httpContext.Response.StatusCode >= 500)
            return LogEventLevel.Error;

        if (httpContext.Response.StatusCode >= 400)
            return LogEventLevel.Warning;

        return LogEventLevel.Information;
    }

    private static void Enrich(IDiagnosticContext context, HttpContext httpContext)
    {
        var path = httpContext.Request.Path.Value ?? string.Empty;

        context.Set("RequestHost", httpContext.Request.Host.Value);
        context.Set("RequestScheme", httpContext.Request.Scheme);

        var userId = httpContext.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
            context.Set("UserId", userId);

        if (IsBusinessRequest(path))
            context.Set("BusinessArea", ResolveBusinessArea(path));
    }

    private static bool IsBusinessRequest(string? path) =>
        !string.IsNullOrEmpty(path) &&
        BusinessPathSegments.Any(segment =>
            path.Contains(segment, StringComparison.OrdinalIgnoreCase));

    private static string ResolveBusinessArea(string path)
    {
        if (path.Contains("payment", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("webhook", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("thawani", StringComparison.OrdinalIgnoreCase))
            return "Payments";

        if (path.Contains("order", StringComparison.OrdinalIgnoreCase))
            return "Orders";

        if (path.Contains("invoice", StringComparison.OrdinalIgnoreCase))
            return "Invoices";

        return "Commerce";
    }
}
