namespace DebugOman.Web.Models;

public sealed class ErrorResponse
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public int StatusCode { get; init; }

    public string TraceId { get; init; } = string.Empty;

    public string? Detail { get; init; }
}
