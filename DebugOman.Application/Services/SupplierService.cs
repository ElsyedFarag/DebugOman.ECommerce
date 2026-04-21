using DebugOman.Application.Interfaces;
using DebugOman.Application.Services;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class SupplierService : ISupplierService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SupplierService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        private IRepository<Supplier> Repo => _unitOfWork.Repository<Supplier>();

        public async Task<IEnumerable<Supplier>> GetAllAsync()
            => await Repo.GetAllAsync(asNoTracking: true);

        public async Task<Supplier?> GetByIdAsync(int id)
            => await Repo.FirstOrDefaultAsync(s => s.Id == id);

        public async Task<Supplier> CreateAsync(Supplier supplier)
        {
            await Repo.AddAsync(supplier);
            await _unitOfWork.SaveChangesAsync();
            return supplier;
        }

        public async Task UpdateAsync(Supplier supplier)
        {
            Repo.Update(supplier);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await GetByIdAsync(id);
            if (entity == null) return;

            Repo.Delete(entity);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task ToggleStatusAsync(int id)
        {
            var entity = await GetByIdAsync(id);
            if (entity == null) return;

            entity.IsActive = !entity.IsActive;
            Repo.Update(entity);

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<Supplier>> SearchAsync(string keyword)
            => await Repo.GetAllAsync(s => s.Name.Contains(keyword), asNoTracking: true);

        public async Task<IEnumerable<Supplier>> GetActiveSuppliersAsync()
            => await Repo.GetAllAsync(s => s.IsActive, asNoTracking: true);

        public async Task<IEnumerable<Supplier>> GetTopRatedSuppliersAsync(int count = 10)
        {
            var data = await Repo.GetAllAsync(
                s => s.IsActive,
                q => q.OrderByDescending(x => x.Rating),
                asNoTracking: true);

            return data.Take(count);
        }

        public async Task UpdateSupplierRatingAsync(int supplierId, decimal rating)
        {
            var entity = await GetByIdAsync(supplierId);
            if (entity == null) return;

            entity.Rating = rating;
            Repo.Update(entity);

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task IncrementDelayCountAsync(int supplierId)
        {
            var entity = await GetByIdAsync(supplierId);
            if (entity == null) return;

            entity.DelayCount++;
            Repo.Update(entity);

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<decimal> GetSupplierAverageRatingAsync(int supplierId)
        {
            var entity = await GetByIdAsync(supplierId);
            return entity?.Rating ?? 0;
        }
    }
}



