using DebugOman.Application.ViewModels.Suppliers;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface ISupplierService
    {
        // CRUD
        Task<IEnumerable<Supplier>> GetAllAsync();
        Task<Supplier?> GetByIdAsync(int id);
        Task<Supplier> CreateAsync(CreateSupplierViewModel createSupplierViewModel);
        Task UpdateAsync(UpdateSupplierViewModel updateSupplierViewModel);
        Task DeleteAsync(int id);
        Task ToggleStatusAsync(int id);

        // Search
        Task<IEnumerable<Supplier>> SearchAsync(string keyword);
        Task<IEnumerable<Supplier>> GetActiveSuppliersAsync();
        Task<IEnumerable<Supplier>> GetTopRatedSuppliersAsync(int count = 10);

        // Analytics
        Task UpdateSupplierRatingAsync(int supplierId, decimal rating);
        Task IncrementDelayCountAsync(int supplierId);
        Task<decimal> GetSupplierAverageRatingAsync(int supplierId);
    }
}
