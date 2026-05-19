using DebugOman.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return PhysicalFile(
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/iot-robotics-hub/index.html"),
            "text/html"
        );
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(string? traceId = null, int? statusCode = null)
    {
        var model = new ErrorPageViewModel
        {
            TraceId = traceId ?? HttpContext.TraceIdentifier,
            StatusCode = statusCode ?? StatusCodes.Status500InternalServerError,
            Message = HttpContext.Items["GlobalExceptionMessage"] as string
                ?? "An unexpected error occurred. Please try again later."
        };

        Response.StatusCode = model.StatusCode;
        return View(model);
    }
}