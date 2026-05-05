using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Services
{
    public class BannerService : IBannerService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BannerService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<Banner>> GetAllAsync()
        {
            var data = await _unitOfWork.Repository<Banner>().GetAllAsync();
            return data.OrderBy(x => x.Order);
        }

        public async Task<IEnumerable<Banner>> GetActiveAsync()
        {
            var data = await _unitOfWork.Repository<Banner>().GetAllAsync(b => b.IsActive);
            return data.OrderBy(x => x.Order);
        }

        public async Task<Banner?> GetByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Banner>().GetByIdAsync(id);
        }

        public async Task AddAsync(Banner banner)
        {
            await _unitOfWork.Repository<Banner>().AddAsync(banner);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task UpdateAsync(Banner banner)
        {
            _unitOfWork.Repository<Banner>().Update(banner);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var banner = await _unitOfWork.Repository<Banner>().GetByIdAsync(id);
            if (banner == null) return;

            _unitOfWork.Repository<Banner>().Delete(banner);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}