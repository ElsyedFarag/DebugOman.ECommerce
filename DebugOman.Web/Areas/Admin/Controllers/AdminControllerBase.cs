using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public abstract class AdminControllerBase : Controller
    {
        protected ILogger Logger { get; }

        protected AdminControllerBase(ILogger logger)
        {
            Logger = logger;
        }

        protected string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";

        protected string CurrentUserName =>
            User.Identity?.Name ?? "System";

        // Backward-compatible aliases while migrating controllers incrementally.
        protected ILogger _logger => Logger;
        protected string GetCurrentUserId() => CurrentUserId;
        protected string GetCurrentUserName() => CurrentUserName;

        protected string ControllerName =>
            ControllerContext.RouteData.Values["controller"]?.ToString() ?? "Unknown";

    }
}
