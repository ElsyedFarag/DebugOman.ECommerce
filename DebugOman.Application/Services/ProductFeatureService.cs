using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;


namespace DebugOman.Application.Services
{
    public class ProductFeatureService : IProductFeatureService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductFeatureService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }



        // ========================
        // Features CRUD
        // ========================

        public async Task<IEnumerable<ProductFeatureViewModel>> GetAllFeaturesAsync()
        {
            var features = await _unitOfWork.Repository<ProductFeature>()
                .GetAllAsync();

            return features
                .Select(f => new ProductFeatureViewModel
                {
                    Id = f.Id,
                    Name = f.Name,
                    Icon = f.Icon,
                    Description = f.Description
                })
                .ToList();
        }

        public async Task<ProductFeatureViewModel?> GetFeatureByIdAsync(int id)
        {
            return await _unitOfWork.Repository<ProductFeature>()
                .Query()
                .Where(f => f.Id == id)
                .Select(f => new ProductFeatureViewModel
                {
                    Id = f.Id,
                    Name = f.Name,
                    Icon = f.Icon,
                    Description = f.Description
                })
                .FirstOrDefaultAsync();
        }

        public async Task<ProductFeature> CreateFeatureAsync(CreateProductFeatureViewModel model)
        {
            var feature = new ProductFeature
            {
                Name = model.Name,
                Icon = model.Icon,
                Description = model.Description
            };

            await _unitOfWork.Repository<ProductFeature>().AddAsync(feature);
            await _unitOfWork.SaveChangesAsync();

            return feature;
        }

        public async Task UpdateFeatureAsync(ProductFeature feature)
        {
            _unitOfWork.Repository<ProductFeature>().Update(feature);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteFeatureAsync(int id)
        {
            var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
            if (feature == null) return;

            _unitOfWork.Repository<ProductFeature>().Delete(feature);
            await _unitOfWork.SaveChangesAsync();
        }

        // ========================
        // Product Features
        // ========================

        public async Task<IEnumerable<ProductFeatureViewModel>> GetProductFeaturesAsync(int productId)
        {
            return await _unitOfWork.Repository<ProductProductFeature>()
                .Where(pf => pf.ProductId == productId)
                .Select(pf => new ProductFeatureViewModel
                {
                    Id = pf.Feature.Id,
                    Name = pf.Feature.Name,
                    Icon = pf.Feature.Icon,
                    Description = pf.Feature.Description,
                    Value = pf.Value
                })
                .ToListAsync();
        }

        public async Task<bool> AssignFeatureToProductAsync(AssignFeatureToProductViewModel model)
        {
            var exists = await _unitOfWork.Repository<ProductProductFeature>()
                .ExistsAsync(x => x.ProductId == model.ProductId && x.FeatureId == model.FeatureId);

            if (exists) return false;

            var entity = new ProductProductFeature
            {
                ProductId = model.ProductId,
                FeatureId = model.FeatureId,
                Value = model.Value
            };

            await _unitOfWork.Repository<ProductProductFeature>().AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> RemoveFeatureFromProductAsync(int productId, int featureId)
        {
            var entity = await _unitOfWork.Repository<ProductProductFeature>()
                .FirstOrDefaultAsync(x => x.ProductId == productId && x.FeatureId == featureId);

            if (entity == null) return false;

            _unitOfWork.Repository<ProductProductFeature>().Delete(entity);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> UpdateFeatureValueAsync(int productId, int featureId, string value)
        {
            var entity = await _unitOfWork.Repository<ProductProductFeature>()
                .FirstOrDefaultAsync(x => x.ProductId == productId && x.FeatureId == featureId);

            if (entity == null) return false;

            entity.Value = value;

            _unitOfWork.Repository<ProductProductFeature>().Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }
    }
}
