using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Categories;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;

        public CategoryService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<Category>> GetAllAsync()
        {
            var data = await _unitOfWork.Repository<Category>()
                .Query()
                .Include(c => c.Products)
                .ToListAsync();

            return data;
        }

        public async Task<IEnumerable<CategorySelectListViewModel>> GetCategoriesSelectList()
        {
            return await _unitOfWork.Repository<Category>()
                .Query()
                .Select(c => new CategorySelectListViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();
        }

        public async Task<CategoryDetailsViewModel?> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Category>()
                .Query()
                .Where(c => c.Id == id)
                .Select(c => new CategoryDetailsViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Color = c.Color,
                    Icon = c.Icon,
                    Description = c.Description,
                    ParentCategoryId = c.ParentCategoryId,
                    ParentCategoryName = c.ParentCategory != null ? c.ParentCategory.Name : null,
                    SubCategoriesCount = c.SubCategories.Count(),
                    ProductsCount = c.Products.Count(),
                    SubCategories = c.SubCategories.Select(s => new SubCategoryViewModel
                    {
                        Name = s.Name,
                        Slug = s.Slug
                    }).ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<CategoryDetailsViewModel?> GetBySlugAsync(string slug)
        {
            return await _unitOfWork.Repository<Category>()
                .Query()
                .Where(c => c.Slug == slug)
                .Select(c => new CategoryDetailsViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Icon = c.Icon,
                    Color = c.Color,
                    Description = c.Description
                })
                .FirstOrDefaultAsync();
        }

        public async Task<CategoryDetailsViewModel> CreateAsync(CreateCategoryViewModel model, string userId, string userName)
        {
            if (await ExistsAsync(model.Name))
                throw new Exception("Category already exists");

            var entity = new Category
            {
                Name = model.Name,
                Color = model.Color,
                Icon = model.Icon,
                Slug = model.Slug,
                Description = model.Description,
                ParentCategoryId = model.ParentCategoryId
            };

            await _unitOfWork.Repository<Category>().AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return new CategoryDetailsViewModel
            {
                Id = entity.Id,
                Name = entity.Name,
                Slug = entity.Slug,
                Icon = entity.Icon,
                Color = entity.Color,
                Description = entity.Description
            };
        }

        public async Task UpdateAsync(EditCategoryViewModel model, string userId, string userName)
        {
            var repo = _unitOfWork.Repository<Category>();

            var entity = await repo.GetByIdAsync(model.Id);
            if (entity == null)
                throw new Exception("Category not found");

            entity.Name = model.Name;
            entity.Slug = model.Slug;
            entity.Color = model.Color;
            entity.Icon = model.Icon;
            entity.Description = model.Description;
            entity.ParentCategoryId = model.ParentCategoryId;

            repo.Update(entity);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id, string userId, string userName)
        {
            var repo = _unitOfWork.Repository<Category>();

            var entity = await repo.GetByIdAsync(id);
            if (entity == null)
                throw new Exception("Category not found");

            repo.Delete(entity);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(string name)
        {
            return await _unitOfWork.Repository<Category>()
                .ExistsAsync(x => x.Name == name);
        }
    }
}