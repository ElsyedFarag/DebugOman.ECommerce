using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class ProductSupplierService : IProductSupplierService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ProductSupplierService> _logger;

        public ProductSupplierService(
            IUnitOfWork unitOfWork,
            ILogger<ProductSupplierService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<IEnumerable<ProductSupplier>> GetProductSuppliersAsync(int productId)
        {
            try
            {
                return await _unitOfWork.Repository<ProductSupplier>()
                    .GetAllAsync(
                        ps => ps.ProductId == productId,
                        include: q => q
                            .Include(ps => ps.Supplier)
                            .Include(ps => ps.Product),
                        asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product suppliers for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<Supplier>> GetAvailableSuppliersForProductAsync(int productId)
        {
            try
            {
                var assignedSupplierIds = await _unitOfWork.Repository<ProductSupplier>()
                    .Query()
                    .Where(ps => ps.ProductId == productId)
                    .Select(ps => ps.SupplierId)
                    .ToListAsync();

                return await _unitOfWork.Repository<Supplier>()
                    .GetAllAsync(s => !assignedSupplierIds.Contains(s.Id) && s.IsActive, asNoTracking: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available suppliers for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<ProductSupplier?> GetProductSupplierAsync(int productId, int supplierId)
        {
            try
            {
                return await _unitOfWork.Repository<ProductSupplier>()
                    .FirstOrDefaultAsync(ps => ps.ProductId == productId && ps.SupplierId == supplierId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product supplier for product ID: {ProductId}, supplier ID: {SupplierId}", productId, supplierId);
                throw;
            }
        }

        public async Task<ProductSupplier?> GetPrimarySupplierAsync(int productId)
        {
            try
            {
                return await _unitOfWork.Repository<ProductSupplier>()
                    .FirstOrDefaultAsync(ps => ps.ProductId == productId && ps.IsPrimary,
                        include: q => q.Include(ps => ps.Supplier));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting primary supplier for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<ProductSupplier> AssignSupplierToProductAsync(
            int productId,
            int supplierId,
            decimal purchasePrice,
            int minimumOrderQuantity,
            int leadTimeDays,
            bool isPrimary)
        {
            try
            {
                // Check if already assigned
                var existing = await GetProductSupplierAsync(productId, supplierId);
                if (existing != null)
                    throw new InvalidOperationException("Supplier is already assigned to this product");

                // Validate product exists
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
                if (product == null)
                    throw new InvalidOperationException("Product not found");

                // Validate supplier exists
                var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(supplierId);
                if (supplier == null)
                    throw new InvalidOperationException("Supplier not found");

                var productSupplier = new ProductSupplier
                {
                    ProductId = productId,
                    SupplierId = supplierId,
                    PurchasePrice = purchasePrice,
                    MinimumOrderQuantity = minimumOrderQuantity,
                    LeadTimeDays = leadTimeDays,
                    IsPrimary = isPrimary,
                    CreatedAt = DateTime.UtcNow
                };

                // If this is primary, remove primary flag from other suppliers
                if (isPrimary)
                {
                    await RemovePrimaryFlagFromOtherSuppliers(productId);
                }

                await _unitOfWork.Repository<ProductSupplier>().AddAsync(productSupplier);
                await _unitOfWork.SaveChangesAsync();

                return productSupplier;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning supplier {SupplierId} to product {ProductId}", supplierId, productId);
                throw;
            }
        }

        public async Task<bool> UpdateProductSupplierAsync(
            int productId,
            int supplierId,
            decimal purchasePrice,
            int minimumOrderQuantity,
            int leadTimeDays,
            bool isPrimary)
        {
            try
            {
                var productSupplier = await GetProductSupplierAsync(productId, supplierId);
                if (productSupplier == null) return false;

                productSupplier.PurchasePrice = purchasePrice;
                productSupplier.MinimumOrderQuantity = minimumOrderQuantity;
                productSupplier.LeadTimeDays = leadTimeDays;

                if (isPrimary && !productSupplier.IsPrimary)
                {
                    await RemovePrimaryFlagFromOtherSuppliers(productId);
                    productSupplier.IsPrimary = true;
                }
                else if (!isPrimary)
                {
                    productSupplier.IsPrimary = false;
                }

                productSupplier.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<ProductSupplier>().Update(productSupplier);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product supplier for product {ProductId}, supplier {SupplierId}", productId, supplierId);
                throw;
            }
        }

        public async Task<bool> RemoveSupplierFromProductAsync(int productId, int supplierId)
        {
            try
            {
                var productSupplier = await GetProductSupplierAsync(productId, supplierId);
                if (productSupplier == null) return false;

                _unitOfWork.Repository<ProductSupplier>().Delete(productSupplier);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing supplier {SupplierId} from product {ProductId}", supplierId, productId);
                throw;
            }
        }

        public async Task<bool> SetPrimarySupplierAsync(int productId, int supplierId)
        {
            try
            {
                var productSupplier = await GetProductSupplierAsync(productId, supplierId);
                if (productSupplier == null) return false;

                await RemovePrimaryFlagFromOtherSuppliers(productId);

                productSupplier.IsPrimary = true;
                productSupplier.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<ProductSupplier>().Update(productSupplier);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting primary supplier for product {ProductId}", productId);
                throw;
            }
        }

        public async Task<decimal> GetBestPurchasePriceAsync(int productId)
        {
            try
            {
                var suppliers = await _unitOfWork.Repository<ProductSupplier>()
                    .GetAllAsync(ps => ps.ProductId == productId, asNoTracking: true);

                return suppliers.Any() ? suppliers.Min(ps => ps.PurchasePrice) : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting best purchase price for product {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<SupplierProductReport>> GetSupplierProductReportAsync(int supplierId)
        {
            try
            {
                var report = await _unitOfWork.Repository<ProductSupplier>()
                    .GetAllAsync(
                        ps => ps.SupplierId == supplierId,
                        include: q => q
                            .Include(ps => ps.Product)
                            .ThenInclude(p => p.Inventories),
                        asNoTracking: true);

                return report.Select(ps => new SupplierProductReport
                {
                    ProductName = ps.Product.Name,
                    ProductSku = ps.Product.Sku,
                    PurchasePrice = ps.PurchasePrice,
                    MinimumOrderQuantity = ps.MinimumOrderQuantity,
                    LeadTimeDays = ps.LeadTimeDays,
                    IsPrimary = ps.IsPrimary,
                    CurrentSellingPrice = ps.Product.Price,
                    ProfitMargin = ps.Product.Price - ps.PurchasePrice,
                    CurrentStock = ps.Product.Inventories.FirstOrDefault()?.AvailableQuantity ?? 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting supplier product report for supplier {SupplierId}", supplierId);
                throw;
            }
        }

        public async Task<bool> BulkAssignProductsAsync(
            int supplierId,
            List<(int ProductId, decimal PurchasePrice, int MinOrderQty, int LeadTimeDays, bool IsPrimary)> products)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var product in products)
                {
                    await AssignSupplierToProductAsync(
                        product.ProductId,
                        supplierId,
                        product.PurchasePrice,
                        product.MinOrderQty,
                        product.LeadTimeDays,
                        product.IsPrimary);
                }

                await _unitOfWork.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.CommitAsync();
                _logger.LogError(ex, "Error bulk assigning products to supplier {SupplierId}", supplierId);
                throw;
            }
        }

        public async Task<bool> BulkUpdatePurchasePricesAsync(Dictionary<int, decimal> priceUpdates)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var update in priceUpdates)
                {
                    var productSupplier = await _unitOfWork.Repository<ProductSupplier>().GetByIdAsync(update.Key);
                    if (productSupplier != null)
                    {
                        productSupplier.PurchasePrice = update.Value;
                        productSupplier.UpdatedAt = DateTime.UtcNow;
                        _unitOfWork.Repository<ProductSupplier>().Update(productSupplier);
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.CommitAsync();
                _logger.LogError(ex, "Error bulk updating purchase prices");
                throw;
            }
        }

        private async Task RemovePrimaryFlagFromOtherSuppliers(int productId)
        {
            var suppliers = await _unitOfWork.Repository<ProductSupplier>()
                .GetAllAsync(ps => ps.ProductId == productId && ps.IsPrimary);

            foreach (var supplier in suppliers)
            {
                supplier.IsPrimary = false;
                _unitOfWork.Repository<ProductSupplier>().Update(supplier);
            }
        }
    }
}