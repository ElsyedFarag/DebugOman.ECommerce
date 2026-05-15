using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SiteSettingsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<SiteSettingsController> _logger;

        public SiteSettingsController(IUnitOfWork unitOfWork, ILogger<SiteSettingsController> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetSettings()
        {
            try
            {
                var settings = await _unitOfWork.Repository<SiteSettings>()
                    .Query()
                    .FirstOrDefaultAsync();

                if (settings == null)
                {
                    settings = new SiteSettings();
                    await _unitOfWork.Repository<SiteSettings>().AddAsync(settings);
                    await _unitOfWork.SaveChangesAsync();
                }

                return Ok(new { success = true, data = settings });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting site settings");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

    }
}