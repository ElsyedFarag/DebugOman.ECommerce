using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace DebugOman.Web.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IProductCoreService _productCoreService;

        public ProductsController(IProductCoreService productCoreService)
        {
            _productCoreService = productCoreService;
        }

        // صفحة كاملة (SPA Entry)
        public IActionResult Index()
        {
            return View();
        }

        // 🔥 HTMX Endpoint (Partial only)
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var products = await _productCoreService.GetAllAsync();
            return PartialView("_ProductsList", products);
        }
    }
}