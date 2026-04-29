using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IProductSupplierService
    {
        // Get Operations
        Task<IEnumerable<ProductSupplier>> GetProductSuppliersAsync(int productId);
        Task<IEnumerable<Supplier>> GetAvailableSuppliersForProductAsync(int productId);
        Task<ProductSupplier?> GetProductSupplierAsync(int productId, int supplierId);
        Task<ProductSupplier?> GetPrimarySupplierAsync(int productId);
        Task<decimal> GetBestPurchasePriceAsync(int productId);

        // Assignment Operations
        Task<ProductSupplier> AssignSupplierToProductAsync(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary);
        Task<bool> UpdateProductSupplierAsync(int productId, int supplierId, decimal purchasePrice, int minimumOrderQuantity, int leadTimeDays, bool isPrimary);
        Task<bool> RemoveSupplierFromProductAsync(int productId, int supplierId);
        Task<bool> SetPrimarySupplierAsync(int productId, int supplierId);

        // Reporting
        Task<IEnumerable<SupplierProductReport>> GetSupplierProductReportAsync(int supplierId);

        // Bulk Operations
        Task<bool> BulkAssignProductsAsync(int supplierId, List<(int ProductId, decimal PurchasePrice, int MinOrderQty, int LeadTimeDays, bool IsPrimary)> products);
        Task<bool> BulkUpdatePurchasePricesAsync(Dictionary<int, decimal> priceUpdates);
    }

    public class SupplierProductReport
    {
        public string ProductName { get; set; }
        public string ProductSku { get; set; }
        public decimal PurchasePrice { get; set; }
        public int MinimumOrderQuantity { get; set; }
        public int LeadTimeDays { get; set; }
        public bool IsPrimary { get; set; }
        public decimal CurrentSellingPrice { get; set; }
        public decimal ProfitMargin { get; set; }
        public int CurrentStock { get; set; }
    }
}