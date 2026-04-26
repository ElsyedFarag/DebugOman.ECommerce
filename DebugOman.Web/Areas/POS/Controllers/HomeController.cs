using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.POS.Controllers
{
    [Area("POS")]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
