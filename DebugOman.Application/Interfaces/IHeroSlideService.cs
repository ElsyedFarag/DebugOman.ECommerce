using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.Interfaces
{
    public interface IHeroSlideService
    {
        Task<IEnumerable<HeroSlide>> GetActiveSlidesAsync();
        Task<IEnumerable<HeroSlide>> GetAllAsync();
        Task<HeroSlide> GetByIdAsync(int id);
        Task<HeroSlide> CreateAsync(HeroSlide slide, IFormFile? imageFile = null);
        Task UpdateAsync(HeroSlide slide, IFormFile? imageFile = null);
        Task DeleteAsync(int id);
        Task ToggleActiveAsync(int id);
    }
}