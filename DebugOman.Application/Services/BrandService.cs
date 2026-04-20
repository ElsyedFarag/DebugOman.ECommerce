using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class BrandService : IBrandService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BrandService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<Brand>> GetAllAsync()
        {
            return await _unitOfWork.Repository<Brand>()
                .GetAllAsync();
        }

        public async Task<Brand?> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Brand>()
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<Brand?> GetBySlugAsync(string slug)
        {
            return await _unitOfWork.Repository<Brand>()
                .FirstOrDefaultAsync(x => x.Slug == slug);
        }

        public async Task<Brand> CreateAsync(Brand brand)
        {
            var exists = await ExistsAsync(brand.Name);
            if (exists)
                throw new Exception("Brand already exists");

            await _unitOfWork.Repository<Brand>().AddAsync(brand);
            await _unitOfWork.SaveChangesAsync();

            return brand;
        }

        public async Task UpdateAsync(Brand brand)
        {
            var repo = _unitOfWork.Repository<Brand>();

            var existing = await repo.GetByIdAsync(brand.Id);
            if (existing == null)
                throw new Exception("Brand not found");

            existing.Name = brand.Name;
            existing.Slug = brand.Slug;
            existing.Description = brand.Description;
            existing.Logo = brand.Logo;
            existing.IsActive = brand.IsActive;

            repo.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var repo = _unitOfWork.Repository<Brand>();

            var brand = await repo.GetByIdAsync(id);
            if (brand == null)
                throw new Exception("Brand not found");

            repo.Delete(brand);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(string name)
        {
            return await _unitOfWork.Repository<Brand>()
                .ExistsAsync(x => x.Name == name);
        }
    }
}