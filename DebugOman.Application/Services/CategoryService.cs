using DebugOman.Application.Interfaces;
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
            return await _unitOfWork.Repository<Category>()
                .GetAllAsync(
                    include: q => q.Include(x => x.SubCategories)
                );
        }

        public async Task<Category?> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Category>()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    include: q => q
                        .Include(x => x.ParentCategory)
                        .Include(x => x.SubCategories)
                );
        }

        public async Task<Category?> GetBySlugAsync(string slug)
        {
            return await _unitOfWork.Repository<Category>()
                .FirstOrDefaultAsync(x => x.Slug == slug);
        }

        public async Task<Category> CreateAsync(Category category)
        {
            // منع تكرار الاسم
            var exists = await ExistsAsync(category.Name);
            if (exists)
                throw new Exception("Category already exists");

            await _unitOfWork.Repository<Category>().AddAsync(category);
            await _unitOfWork.SaveChangesAsync();

            return category;
        }

        public async Task UpdateAsync(Category category)
        {
            var repo = _unitOfWork.Repository<Category>();

            var existing = await repo.GetByIdAsync(category.Id);
            if (existing == null)
                throw new Exception("Category not found");

            // تحديث القيم
            existing.Name = category.Name;
            existing.Slug = category.Slug;
            existing.Description = category.Description;
            existing.ParentCategoryId = category.ParentCategoryId;

            repo.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var repo = _unitOfWork.Repository<Category>();

            var category = await repo.GetByIdAsync(id);
            if (category == null)
                throw new Exception("Category not found");

            repo.Delete(category);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(string name)
        {
            return await _unitOfWork.Repository<Category>()
                .ExistsAsync(x => x.Name == name);
        }
    }
}