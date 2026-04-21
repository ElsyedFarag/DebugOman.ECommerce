using DebugOman.Domain.Entities;


namespace DebugOman.Application.Interfaces
{
    public interface ISupplierProductService
    {
        Task AssignProductAsync(int supplierId, int productId, decimal purchasePrice, int moq, int leadTimeDays, bool isPrimary);

        Task RemoveProductAsync(int supplierId, int productId);

        Task<IEnumerable<ProductSupplier>> GetSupplierProductsAsync(int supplierId);

        Task<IEnumerable<ProductSupplier>> GetProductSuppliersAsync(int productId);

        Task<ProductSupplier?> GetBestSupplierForProductAsync(int productId);

        Task SetPrimarySupplierAsync(int productId, int supplierId);

        Task UpdateSupplierProductPriceAsync(int supplierId, int productId, decimal newPrice);
    }
}