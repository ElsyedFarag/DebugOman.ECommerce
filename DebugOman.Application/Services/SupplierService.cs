using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Suppliers;
using DebugOman.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class SupplierService : ISupplierService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<SupplierService> _logger;

        public SupplierService(IUnitOfWork unitOfWork, ILogger<SupplierService> logger)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IEnumerable<Supplier>> GetAllAsync()
        {
            try
            {
                return await _unitOfWork.Repository<Supplier>().GetAllAsync(asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all suppliers");
                throw;
            }
        }

        public async Task<Supplier?> GetByIdAsync(int id)
        {
            if (id <= 0) return null;

            try
            {
                return await _unitOfWork.Repository<Supplier>().FirstOrDefaultAsync(s => s.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting supplier by id: {Id}", id);
                throw;
            }
        }

        public async Task<Supplier> CreateAsync(CreateSupplierViewModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            ValidateCreateViewModel(model);

            var supplier = new Supplier
            {
                Name = model.Name.Trim(),
                Email = model.ContactEmail?.Trim(),
                Phone = model.ContactPhone?.Trim(),
                Address = model.Address?.Trim(),
                IsActive = model.IsActive,
                Rating = 0,
                DelayCount = 0,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _unitOfWork.Repository<Supplier>().AddAsync(supplier);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Supplier created successfully: {SupplierName} (ID: {SupplierId})", supplier.Name, supplier.Id);
                return supplier;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating supplier: {SupplierName}", model.Name);
                throw;
            }
        }

        public async Task UpdateAsync(UpdateSupplierViewModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (model.Id <= 0) throw new ArgumentException("Invalid supplier ID", nameof(model.Id));

            var entity = await GetByIdAsync(model.Id);
            if (entity == null)
            {
                throw new InvalidOperationException($"Supplier with ID {model.Id} not found");
            }

            ValidateUpdateViewModel(model);

            entity.Name = model.Name.Trim();
            entity.Email = model.ContactEmail?.Trim();
            entity.Phone = model.ContactPhone?.Trim();
            entity.Address = model.Address?.Trim();
            entity.IsActive = model.IsActive;
            entity.UpdatedAt = DateTime.UtcNow;

            try
            {
                _unitOfWork.Repository<Supplier>().Update(entity);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Supplier updated successfully: {SupplierName} (ID: {SupplierId})", entity.Name, entity.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating supplier: {SupplierId}", model.Id);
                throw;
            }
        }

        public async Task DeleteAsync(int id)
        {
            if (id <= 0) throw new ArgumentException("Invalid supplier ID", nameof(id));

            var entity = await GetByIdAsync(id);
            if (entity == null)
            {
                _logger.LogWarning("Attempted to delete non-existent supplier: {SupplierId}", id);
                return;
            }

            try
            {
                _unitOfWork.Repository<Supplier>().Delete(entity);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Supplier deleted successfully: {SupplierName} (ID: {SupplierId})", entity.Name, entity.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting supplier: {SupplierId}", id);
                throw;
            }
        }

        public async Task ToggleStatusAsync(int id)
        {
            if (id <= 0) throw new ArgumentException("Invalid supplier ID", nameof(id));

            var entity = await GetByIdAsync(id);
            if (entity == null)
            {
                _logger.LogWarning("Attempted to toggle status of non-existent supplier: {SupplierId}", id);
                return;
            }

            entity.IsActive = !entity.IsActive;
            entity.UpdatedAt = DateTime.UtcNow;

            try
            {
                _unitOfWork.Repository<Supplier>().Update(entity);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Supplier status toggled: {SupplierName} (ID: {SupplierId}) - New Status: {IsActive}",
                    entity.Name, entity.Id, entity.IsActive);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling supplier status: {SupplierId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<Supplier>> SearchAsync(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return await GetAllAsync();

            try
            {
                keyword = keyword.Trim();
                return await _unitOfWork.Repository<Supplier>().GetAllAsync(
                    s => s.Name.Contains(keyword) ||
                         s.Email.Contains(keyword) ||
                         s.Phone.Contains(keyword),
                    asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching suppliers with keyword: {Keyword}", keyword);
                throw;
            }
        }

        public async Task<IEnumerable<Supplier>> GetActiveSuppliersAsync()
        {
            try
            {
                return await _unitOfWork.Repository<Supplier>().GetAllAsync(
                    s => s.IsActive,
                    asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active suppliers");
                throw;
            }
        }

        public async Task<IEnumerable<Supplier>> GetTopRatedSuppliersAsync(int count = 10)
        {
            if (count <= 0) count = 10;
            if (count > 100) count = 100;

            try
            {
                var data = await _unitOfWork.Repository<Supplier>().GetAllAsync(
                    s => s.IsActive,
                    q => q.OrderByDescending(x => x.Rating),
                    asNoTracking: true);

                return data.Take(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top rated suppliers, count: {Count}", count);
                throw;
            }
        }

        public async Task UpdateSupplierRatingAsync(int supplierId, decimal rating)
        {
            if (supplierId <= 0) throw new ArgumentException("Invalid supplier ID", nameof(supplierId));

            rating = Math.Clamp(rating, 0, 5);

            var entity = await GetByIdAsync(supplierId);
            if (entity == null)
            {
                _logger.LogWarning("Attempted to update rating of non-existent supplier: {SupplierId}", supplierId);
                return;
            }

            entity.Rating = rating;
            entity.UpdatedAt = DateTime.UtcNow;

            try
            {
                _unitOfWork.Repository<Supplier>().Update(entity);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Supplier rating updated: {SupplierName} (ID: {SupplierId}) - New Rating: {Rating}",
                    entity.Name, entity.Id, rating);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating supplier rating: {SupplierId}", supplierId);
                throw;
            }
        }

        public async Task IncrementDelayCountAsync(int supplierId)
        {
            if (supplierId <= 0) throw new ArgumentException("Invalid supplier ID", nameof(supplierId));

            var entity = await GetByIdAsync(supplierId);
            if (entity == null)
            {
                _logger.LogWarning("Attempted to increment delay count of non-existent supplier: {SupplierId}", supplierId);
                return;
            }

            entity.DelayCount++;
            entity.UpdatedAt = DateTime.UtcNow;

            // Auto-adjust rating based on delays
            if (entity.DelayCount > 0)
            {
                var newRating = Math.Max(0, entity.Rating - 0.5m);
                if (newRating != entity.Rating)
                {
                    entity.Rating = newRating;
                    _logger.LogInformation("Supplier rating auto-adjusted due to delay: {SupplierName} (ID: {SupplierId}) - New Rating: {Rating}",
                        entity.Name, entity.Id, newRating);
                }
            }

            try
            {
                _unitOfWork.Repository<Supplier>().Update(entity);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogWarning("Supplier delay count incremented: {SupplierName} (ID: {SupplierId}) - Delay Count: {DelayCount}",
                    entity.Name, entity.Id, entity.DelayCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing supplier delay count: {SupplierId}", supplierId);
                throw;
            }
        }

        public async Task<decimal> GetSupplierAverageRatingAsync(int supplierId)
        {
            if (supplierId <= 0) return 0;

            var entity = await GetByIdAsync(supplierId);
            return entity?.Rating ?? 0;
        }

        #region Private Validation Methods

        private void ValidateCreateViewModel(CreateSupplierViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
                throw new ArgumentException("Supplier name is required", nameof(model.Name));

            if (model.Name.Length > 200)
                throw new ArgumentException("Supplier name cannot exceed 200 characters", nameof(model.Name));

            if (model.ContactEmail != null && model.ContactEmail.Length > 100)
                throw new ArgumentException("Email cannot exceed 100 characters", nameof(model.ContactEmail));

            if (model.ContactPhone != null && model.ContactPhone.Length > 20)
                throw new ArgumentException("Phone cannot exceed 20 characters", nameof(model.ContactPhone));

            if (model.Address != null && model.Address.Length > 500)
                throw new ArgumentException("Address cannot exceed 500 characters", nameof(model.Address));
        }

        private void ValidateUpdateViewModel(UpdateSupplierViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
                throw new ArgumentException("Supplier name is required", nameof(model.Name));

            if (model.Name.Length > 200)
                throw new ArgumentException("Supplier name cannot exceed 200 characters", nameof(model.Name));

            if (model.ContactEmail != null && model.ContactEmail.Length > 100)
                throw new ArgumentException("Email cannot exceed 100 characters", nameof(model.ContactEmail));

            if (model.ContactPhone != null && model.ContactPhone.Length > 20)
                throw new ArgumentException("Phone cannot exceed 20 characters", nameof(model.ContactPhone));

            if (model.Address != null && model.Address.Length > 500)
                throw new ArgumentException("Address cannot exceed 500 characters", nameof(model.Address));
        }

        #endregion
    }
}