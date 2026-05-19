namespace DebugOman.Web.Models;

public sealed class ErrorPageViewModel
{
    public string Message { get; init; } = "An unexpected error occurred. Please try again later.";

    public int StatusCode { get; init; } = StatusCodes.Status500InternalServerError;

    public string TraceId { get; init; } = string.Empty;
}
