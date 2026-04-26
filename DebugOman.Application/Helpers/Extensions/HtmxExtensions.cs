using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Application.Helpers.Extensions
{
    public static class HtmxExtensions
    {
        public static IActionResult HtmxView(this Controller controller, string viewName, object model = null)
        {
            if (controller.Request.Headers["HX-Request"] == "true")
                return controller.PartialView(viewName, model);

            return controller.View(viewName, model);
        }
    }
}
