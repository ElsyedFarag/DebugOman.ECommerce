using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HeroSlidesController : ControllerBase
    {
        private readonly IHeroSlideService _service;

        public HeroSlidesController(IHeroSlideService service)
        {
            _service = service;
        }

        // ===============================
        // 🔹 Front - Get Active Slides
        // ===============================
        [HttpGet("active")]
        public async Task<IActionResult> GetActive()
        {
            var slides = await _service.GetActiveSlidesAsync();
            return Ok(slides);
        }

        // ===============================
        // 🔹 Admin - Get All
        // ===============================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var slides = await _service.GetAllAsync();
            return Ok(slides);
        }

        // ===============================
        // 🔹 Get By Id
        // ===============================
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var slide = await _service.GetByIdAsync(id);
                return Ok(slide);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
