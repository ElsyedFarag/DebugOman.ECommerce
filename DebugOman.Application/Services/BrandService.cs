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
            try
            {
                // Get raw data without any includes first
                var brands = await _unitOfWork.Repository<Brand>()
                    .GetAllAsync();

                var count = brands.Count();
                Console.WriteLine($"===== BRANDS FROM REPOSITORY: {count} =====");

                foreach (var brand in brands)
                {
                    Console.WriteLine($"Brand: ID={brand.Id}, Name={brand.Name}, Slug={brand.Slug}");
                }

                return brands;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR in GetAllAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IEnumerable<Brand>> GetAllWithIncludesAsync()
        {
            // لجلب البيانات مع المنتجات
            return await _unitOfWork.Repository<Brand>()
                .GetAllAsync(
                    include: q => q.Include(x => x.Products),
                    orderBy: q => q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
                );
        }

        public async Task<IEnumerable<Brand>> GetActiveBrandsAsync()
        {
            return await _unitOfWork.Repository<Brand>()
                .GetAllAsync(
                    predicate: x => x.IsActive,  // استخدم filter بدل predicate
                    include: q => q.Include(x => x.Products),
                    orderBy: q => q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
                );
        }

        public async Task<IEnumerable<Brand>> GetFeaturedBrandsAsync()
        {
            return await _unitOfWork.Repository<Brand>()
                .GetAllAsync(
                    predicate: x => x.IsActive && x.IsFeatured,
                    orderBy: q => q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
                );
        }

        public async Task<Brand?> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Brand>()
                .FirstOrDefaultAsync(
                    predicate: x => x.Id == id,  // استخدم filter
                    include: q => q.Include(x => x.Products)
                );
        }

        public async Task<Brand?> GetBySlugAsync(string slug)
        {
            return await _unitOfWork.Repository<Brand>()
                .FirstOrDefaultAsync(x => x.Slug == slug);
        }

        public async Task<Brand> CreateAsync(Brand brand)
        {
            // Check if brand with same name exists
            var exists = await ExistsAsync(brand.Name);
            if (exists)
                throw new Exception("A brand with this name already exists");

            // Check if slug is unique
            var slugExists = await ExistsBySlugAsync(brand.Slug);
            if (slugExists)
                throw new Exception("A brand with this slug already exists");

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

            // Check name uniqueness (excluding current brand)
            var nameExists = await _unitOfWork.Repository<Brand>()
                .ExistsAsync(x => x.Id != brand.Id && x.Name == brand.Name);
            if (nameExists)
                throw new Exception("Another brand with this name already exists");

            // Check slug uniqueness (excluding current brand)
            var slugExists = await _unitOfWork.Repository<Brand>()
                .ExistsAsync(x => x.Id != brand.Id && x.Slug == brand.Slug);
            if (slugExists)
                throw new Exception("Another brand with this slug already exists");

            // Update all fields
            existing.Name = brand.Name;
            existing.Slug = brand.Slug;
            existing.Description = brand.Description;
            existing.ShortDescription = brand.ShortDescription;
            existing.Logo = brand.Logo;
            existing.BannerImage = brand.BannerImage;
            existing.IsActive = brand.IsActive;
            existing.IsFeatured = brand.IsFeatured;
            existing.DisplayOrder = brand.DisplayOrder;
            existing.MetaTitle = brand.MetaTitle;
            existing.MetaDescription = brand.MetaDescription;
            existing.MetaKeywords = brand.MetaKeywords;
            existing.CanonicalUrl = brand.CanonicalUrl;
            existing.Website = brand.Website;
            existing.Email = brand.Email;
            existing.Phone = brand.Phone;
            existing.Address = brand.Address;
            existing.UpdatedAt = brand.UpdatedAt;
            existing.UpdatedBy = brand.UpdatedBy;

            repo.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var repo = _unitOfWork.Repository<Brand>();

            var brand = await repo.GetByIdAsync(id);
            if (brand == null)
                throw new Exception("Brand not found");

            // Check if brand has products
            if (brand.Products != null && brand.Products.Any())
            {
                throw new Exception($"Cannot delete brand with {brand.Products.Count} associated products. Remove or reassign products first.");
            }

            repo.Delete(brand);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(string name)
        {
            return await _unitOfWork.Repository<Brand>()
                .ExistsAsync(x => x.Name == name);
        }

        public async Task<bool> ExistsBySlugAsync(string slug)
        {
            return await _unitOfWork.Repository<Brand>()
                .ExistsAsync(x => x.Slug == slug);
        }

        public async Task IncrementViewCountAsync(int id)
        {
            var brand = await GetByIdAsync(id);
            if (brand != null)
            {
                brand.ViewCount++;
                _unitOfWork.Repository<Brand>().Update(brand);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task ToggleStatusAsync(int id)
        {
            var brand = await GetByIdAsync(id);
            if (brand != null)
            {
                brand.IsActive = !brand.IsActive;
                _unitOfWork.Repository<Brand>().Update(brand);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task UpdateDisplayOrderAsync(int id, int displayOrder)
        {
            var brand = await GetByIdAsync(id);
            if (brand != null)
            {
                brand.DisplayOrder = displayOrder;
                _unitOfWork.Repository<Brand>().Update(brand);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<BrandStatistics> GetStatisticsAsync()
        {
            var brands = await GetAllAsync(); // استخدام الدالة المعدلة

            return new BrandStatistics
            {
                TotalBrands = brands.Count(),
                ActiveBrands = brands.Count(x => x.IsActive),
                InactiveBrands = brands.Count(x => !x.IsActive),
                FeaturedBrands = brands.Count(x => x.IsFeatured),
                TotalProducts = brands.Sum(x => x.Products?.Count ?? 0),
                TotalViews = brands.Sum(x => x.ViewCount),
                BrandsWithLogos = brands.Count(x => !string.IsNullOrEmpty(x.Logo)),
                BrandsWithBanners = brands.Count(x => !string.IsNullOrEmpty(x.BannerImage))
            };
        }
    }
}