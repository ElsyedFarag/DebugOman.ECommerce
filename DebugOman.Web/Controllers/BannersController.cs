using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BannersController : ControllerBase
    {
        private readonly IBannerService _bannerService;

        public BannersController(IBannerService bannerService)
        {
            _bannerService = bannerService;
        }

        [HttpGet("active")]
        public async Task<IActionResult> GetActive()
        {
            var data = await _bannerService.GetActiveAsync();

            var result = data.Select(x => new
            {
                id = x.Id,
                title = x.Title,
                subtitle = x.Subtitle,
                description = x.Description,
                imageUrl = x.ImageUrl,
                buttonText = x.ButtonText,
                buttonLink = x.ButtonLink,
                gradient = x.Gradient
            });

            return Ok(result);
        }
    }
}