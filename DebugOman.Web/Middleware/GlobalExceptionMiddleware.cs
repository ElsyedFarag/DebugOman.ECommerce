using System.Text.Json;
using DebugOman.Web.Models;
using Serilog;

namespace DebugOman.Web.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(RequestDelegate next, IHostEnvironment environment)
    {
        _next = next;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            Log.Warning(
                exception,
                "Exception after response started. TraceId: {TraceId} Path: {Path}",
                context.TraceIdentifier,
                context.Request.Path);
            throw exception;
        }

        var (statusCode, message) = MapException(exception);
        var traceId = context.TraceIdentifier;

        Log.Error(
            exception,
            "Unhandled exception. StatusCode: {StatusCode} TraceId: {TraceId} {Method} {Path}",
            statusCode,
            traceId,
            context.Request.Method,
            context.Request.Path);

        var error = new ErrorResponse
        {
            Success = false,
            Message = message,
            StatusCode = statusCode,
            TraceId = traceId,
            Detail = _environment.IsDevelopment() ? exception.Message : null
        };

        context.Response.Clear();
        context.Response.StatusCode = statusCode;

        if (PrefersJsonResponse(context))
        {
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(error, JsonOptions));
            return;
        }

        context.Items["GlobalExceptionMessage"] = message;
        context.Items["GlobalExceptionStatusCode"] = statusCode;

        var redirectUrl =
            $"/Home/Error?traceId={Uri.EscapeDataString(traceId)}&statusCode={statusCode}";

        context.Response.Redirect(redirectUrl);
    }

    private static (int StatusCode, string Message) MapException(Exception exception)
    {
        return exception switch
        {
            OperationCanceledException => (StatusCodes.Status408RequestTimeout, "The request was cancelled."),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "You are not authorized to perform this action."),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "The requested resource was not found."),
            ArgumentException => (StatusCodes.Status400BadRequest, exception.Message),
            InvalidOperationException => (StatusCodes.Status400BadRequest, exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred. Please try again later.")
        };
    }

    private static bool PrefersJsonResponse(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            return true;

        if (context.Request.Headers.TryGetValue("HX-Request", out var htmx) &&
            htmx == "true")
            return true;

        if (string.Equals(
                context.Request.Headers.XRequestedWith,
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase))
            return true;

        var accept = context.Request.Headers.Accept.ToString();
        if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
            !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }
}
