using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Brands;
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

        // =========================
        // LIST
        // =========================
        public async Task<BrandsManagementViewModel> GetAllAsync()
        {
            var brands = await _unitOfWork.Repository<Brand>()
                .GetAllAsync(
                    include: q => q.Include(x => x.Products),
                    orderBy: q => q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
                );

            var brandList = brands.Select(b => new BrandListItemViewModel
            {
                Id = b.Id,
                Name = b.Name,
                Slug = b.Slug,
                Logo = b.Logo,
                ShortDescription = b.ShortDescription,
                Description = b.Description,
                DisplayOrder = b.DisplayOrder,
                IsActive = b.IsActive,
                IsFeatured = b.IsFeatured,
                ViewCount = b.ViewCount,
                ProductsCount = b.Products?.Count ?? 0,
                Website = b.Website,
                Email = b.Email
            }).ToList();

            return new BrandsManagementViewModel
            {
                Brands = brandList,
                TotalBrands = brandList.Count,
                ActiveBrands = brandList.Count(b => b.IsActive),
                FeaturedBrands = brandList.Count(b => b.IsFeatured),
                TotalProducts = brandList.Sum(b => b.ProductsCount)
            };
        }

        public async Task<IEnumerable<BrandSelectListViewModel>> GetBrandsSelectList()
        {
            return await _unitOfWork.Repository<Brand>()
                .Query()
                .Select(c => new BrandSelectListViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();
        }

        public async Task<BrandsManagementViewModel> GetAllAsync(string searchTerm, string statusFilter, string featuredFilter)
        {
            var query = _unitOfWork.Repository<Brand>()
                .Query().
                   Include(x => x.Products)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(b => b.Name.Contains(searchTerm) ||
                                         b.Slug.Contains(searchTerm) ||
                                         (b.ShortDescription != null && b.ShortDescription.Contains(searchTerm)));
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "all")
            {
                bool isActive = statusFilter == "active";
                query = query.Where(b => b.IsActive == isActive);
            }

            if (!string.IsNullOrEmpty(featuredFilter) && featuredFilter != "all")
            {
                bool isFeatured = featuredFilter == "featured";
                query = query.Where(b => b.IsFeatured == isFeatured);
            }

            var brands = await query
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.Name)
                .ToListAsync();

            var brandList = brands.Select(b => new BrandListItemViewModel
            {
                Id = b.Id,
                Name = b.Name,
                Slug = b.Slug,
                Logo = b.Logo,
                ShortDescription = b.ShortDescription,
                Description = b.Description,
                DisplayOrder = b.DisplayOrder,
                IsActive = b.IsActive,
                IsFeatured = b.IsFeatured,
                ViewCount = b.ViewCount,
                ProductsCount = b.Products?.Count ?? 0,
                Website = b.Website,
                Email = b.Email
            }).ToList();

            return new BrandsManagementViewModel
            {
                Brands = brandList,
                TotalBrands = brandList.Count,
                ActiveBrands = brandList.Count(b => b.IsActive),
                FeaturedBrands = brandList.Count(b => b.IsFeatured),
                TotalProducts = brandList.Sum(b => b.ProductsCount)
            };
        }

        public async Task<IEnumerable<BrandListItemViewModel>> GetActiveBrandsAsync()
        {
            var brands = await _unitOfWork.Repository<Brand>()
                .GetAllAsync(
                    predicate: x => x.IsActive,
                    include: q => q.Include(x => x.Products),
                    orderBy: q => q.OrderBy(x => x.DisplayOrder)
                );

            return brands.Select(b => new BrandListItemViewModel
            {
                Id = b.Id,
                Name = b.Name,
                Slug = b.Slug,
                Logo = b.Logo,
                IsActive = b.IsActive,
                IsFeatured = b.IsFeatured,
                DisplayOrder = b.DisplayOrder,
                ProductsCount = b.Products?.Count ?? 0
            });
        }

        public async Task<IEnumerable<BrandListItemViewModel>> GetFeaturedBrandsAsync()
        {
            var brands = await _unitOfWork.Repository<Brand>()
                .GetAllAsync(
                    predicate: x => x.IsActive && x.IsFeatured,
                    include: q => q.Include(x => x.Products),
                    orderBy: q => q.OrderBy(x => x.DisplayOrder)
                );

            return brands.Select(b => new BrandListItemViewModel
            {
                Id = b.Id,
                Name = b.Name,
                Slug = b.Slug,
                Logo = b.Logo,
                IsActive = b.IsActive,
                IsFeatured = b.IsFeatured,
                ProductsCount = b.Products?.Count ?? 0
            });
        }

        // =========================
        // DETAILS
        // =========================
        public async Task<BrandDetailsViewModel?> GetByIdAsync(int id)
        {
            var brand = await _unitOfWork.Repository<Brand>()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    include: q => q.Include(x => x.Products)
                );

            if (brand == null)
                return null;

            return new BrandDetailsViewModel
            {
                Id = brand.Id,
                Name = brand.Name,
                Slug = brand.Slug,
                ShortDescription = brand.ShortDescription,
                Description = brand.Description,
                DisplayOrder = brand.DisplayOrder,
                IsActive = brand.IsActive,
                IsFeatured = brand.IsFeatured,
                MetaTitle = brand.MetaTitle,
                MetaDescription = brand.MetaDescription,
                MetaKeywords = brand.MetaKeywords,
                CanonicalUrl = brand.CanonicalUrl,
                Website = brand.Website,
                Email = brand.Email,
                Phone = brand.Phone,
                Address = brand.Address,
                Logo = brand.Logo,
                BannerImage = brand.BannerImage,
                ViewCount = brand.ViewCount,
                ProductsCount = brand.Products?.Count ?? 0,
                CreatedAt = brand.CreatedAt,
                CreatedBy = brand.CreatedBy,
                UpdatedAt = brand.UpdatedAt,
                UpdatedBy = brand.UpdatedBy
            };
        }

        public async Task<BrandDetailsViewModel?> GetBySlugAsync(string slug)
        {
            var brand = await _unitOfWork.Repository<Brand>()
                .FirstOrDefaultAsync(x => x.Slug == slug,
                    include: q => q.Include(x => x.Products));

            if (brand == null)
                return null;

            return new BrandDetailsViewModel
            {
                Id = brand.Id,
                Name = brand.Name,
                Slug = brand.Slug,
                Logo = brand.Logo,
                Description = brand.Description,
                ShortDescription = brand.ShortDescription,
                IsActive = brand.IsActive,
                IsFeatured = brand.IsFeatured,
                DisplayOrder = brand.DisplayOrder,
                ViewCount = brand.ViewCount,
                ProductsCount = brand.Products?.Count ?? 0
            };
        }

        // =========================
        // CREATE
        // =========================
        public async Task<int> CreateAsync(CreateBrandViewModel model)
        {
            if (await ExistsAsync(model.Name))
                throw new Exception("Brand name already exists");

            if (await ExistsBySlugAsync(model.Slug))
                throw new Exception("Brand slug already exists");

            var brand = new Brand
            {
                // Basic Info
                Name = model.Name,
                Slug = model.Slug,
                ShortDescription = model.ShortDescription,
                Description = model.Description,
                DisplayOrder = model.DisplayOrder,
                IsActive = model.IsActive,
                IsFeatured = model.IsFeatured,

                // SEO Properties
                MetaTitle = model.MetaTitle,
                MetaDescription = model.MetaDescription,
                MetaKeywords = model.MetaKeywords,
                CanonicalUrl = model.CanonicalUrl,

                // Contact Properties
                Website = model.Website,
                Email = model.Email,
                Phone = model.Phone,
                Address = model.Address,

                // Media
                Logo = model.Logo,
                BannerImage = model.Banner,

                // Timestamps
                CreatedAt = DateTime.UtcNow,
                CreatedBy = model.CreatedBy ?? "System",
                ViewCount = 0
            };

            await _unitOfWork.Repository<Brand>().AddAsync(brand);
            await _unitOfWork.SaveChangesAsync();

            return brand.Id;
        }

        // =========================
        // UPDATE
        // =========================
        public async Task UpdateAsync(EditBrandViewModel model)
        {
            var repo = _unitOfWork.Repository<Brand>();

            var brand = await repo.GetByIdAsync(model.Id);
            if (brand == null)
                throw new Exception("Brand not found");

            // Update basic info
            brand.Name = model.Name;
            brand.Slug = model.Slug;
            brand.Description = model.Description;
            brand.ShortDescription = model.ShortDescription;
            brand.IsActive = model.IsActive;
            brand.IsFeatured = model.IsFeatured;
            brand.DisplayOrder = model.DisplayOrder;

            // Update SEO
            brand.MetaTitle = model.MetaTitle;
            brand.MetaDescription = model.MetaDescription;
            brand.MetaKeywords = model.MetaKeywords;
            brand.CanonicalUrl = model.CanonicalUrl;

            // Update contact
            brand.Website = model.Website;
            brand.Email = model.Email;
            brand.Phone = model.Phone;
            brand.Address = model.Address;

            // Update media paths if changed
            if (!string.IsNullOrEmpty(model.Logo))
                brand.Logo = model.Logo;

            if (!string.IsNullOrEmpty(model.BannerImage))
                brand.BannerImage = model.BannerImage;

            brand.UpdatedAt = DateTime.UtcNow;
            brand.UpdatedBy = model.CreatedBy;

            repo.Update(brand);
            await _unitOfWork.SaveChangesAsync();
        }

        // =========================
        // DELETE
        // =========================
        public async Task DeleteAsync(int id)
        {
            var repo = _unitOfWork.Repository<Brand>();

            var brand = await repo.GetByIdAsync(id);
            if (brand == null)
                throw new Exception("Brand not found");

            repo.Delete(brand);
            await _unitOfWork.SaveChangesAsync();
        }

        // =========================
        // VALIDATION
        // =========================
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

        // =========================
        // ACTIONS
        // =========================
        public async Task IncrementViewCountAsync(int id)
        {
            var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(id);
            if (brand == null) return;

            brand.ViewCount++;
            _unitOfWork.Repository<Brand>().Update(brand);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task ToggleStatusAsync(int id)
        {
            var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(id);
            if (brand == null) return;

            brand.IsActive = !brand.IsActive;
            _unitOfWork.Repository<Brand>().Update(brand);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task UpdateDisplayOrderAsync(int id, int displayOrder)
        {
            var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(id);
            if (brand == null) return;

            brand.DisplayOrder = displayOrder;
            _unitOfWork.Repository<Brand>().Update(brand);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}