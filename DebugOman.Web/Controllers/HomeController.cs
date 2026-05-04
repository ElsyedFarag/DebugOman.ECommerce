using System.Diagnostics;
using DebugOman.Domain.Entities;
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

}