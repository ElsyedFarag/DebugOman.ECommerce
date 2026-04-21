using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class SupplierProductService : ISupplierProductService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SupplierProductService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        private IRepository<ProductSupplier> Repo => _unitOfWork.Repository<ProductSupplier>();

        public async Task AssignProductAsync(int supplierId, int productId, decimal purchasePrice, int moq, int leadTimeDays, bool isPrimary)
        {
            if (isPrimary)
            {
                var existing = await Repo.GetAllAsync(x => x.ProductId == productId);

                foreach (var item in existing)
                    item.IsPrimary = false;
            }

            var entity = new ProductSupplier
            {
                SupplierId = supplierId,
                ProductId = productId,
                PurchasePrice = purchasePrice,
                MinimumOrderQuantity = moq,
                LeadTimeDays = leadTimeDays,
                IsPrimary = isPrimary,
                CreatedAt = DateTime.UtcNow
            };

            await Repo.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task RemoveProductAsync(int supplierId, int productId)
        {
            var entity = await Repo.FirstOrDefaultAsync(
                x => x.SupplierId == supplierId && x.ProductId == productId);

            if (entity == null) return;

            Repo.Delete(entity);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<ProductSupplier>> GetSupplierProductsAsync(int supplierId)
            => await Repo.GetAllAsync(
                x => x.SupplierId == supplierId,
                include: q => q.Include(x => x.Product),
                asNoTracking: true);

        public async Task<IEnumerable<ProductSupplier>> GetProductSuppliersAsync(int productId)
            => await Repo.GetAllAsync(
                x => x.ProductId == productId,
                include: q => q.Include(x => x.Supplier),
                asNoTracking: true);

        public async Task<ProductSupplier?> GetBestSupplierForProductAsync(int productId)
        {
            var data = await Repo.GetAllAsync(
                x => x.ProductId == productId,
                include: q => q.Include(x => x.Supplier),
                asNoTracking: true);

            return data
                .OrderBy(x => x.PurchasePrice)
                .ThenBy(x => x.LeadTimeDays)
                .FirstOrDefault();
        }

        public async Task SetPrimarySupplierAsync(int productId, int supplierId)
        {
            var list = await Repo.GetAllAsync(x => x.ProductId == productId);

            foreach (var item in list)
                item.IsPrimary = item.SupplierId == supplierId;

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task UpdateSupplierProductPriceAsync(int supplierId, int productId, decimal newPrice)
        {
            var entity = await Repo.FirstOrDefaultAsync(
                x => x.SupplierId == supplierId && x.ProductId == productId);

            if (entity == null) return;

            entity.PurchasePrice = newPrice;
            await _unitOfWork.SaveChangesAsync();
        }
    }
}



