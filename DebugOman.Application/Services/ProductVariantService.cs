using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DebugOman.Application.Services
{
    public class ProductVariantService : IProductVariantService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<ProductVariantService> _logger;

        public ProductVariantService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<ProductVariantService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ProductVariantViewModel?> GetByIdAsync(int variantId)
        {
            try
            {
                var variant = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId);
                if (variant == null) return null;

                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(variant.ProductId);
                var basePrice = product?.Price ?? 0;

                return MapToViewModel(variant, basePrice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting variant by ID: {VariantId}", variantId);
                throw;
            }
        }

        public async Task<IEnumerable<ProductVariantViewModel>> GetByProductIdAsync(int productId)
        {
            try
            {
                var variants = await _unitOfWork.Repository<ProductVariant>()
                    .GetAllAsync(v => v.ProductId == productId, asNoTracking: true);

                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
                var basePrice = product?.Price ?? 0;

                return variants.Select(v => MapToViewModel(v, basePrice));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting variants for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<ProductVariant> AddAsync(CreateVariantViewModel model)
        {
            try
            {
                var exists = await _unitOfWork.Repository<ProductVariant>()
                    .ExistsAsync(v => v.Sku == model.Sku && v.ProductId == model.ProductId);

                if (exists)
                    throw new InvalidOperationException($"Variant with SKU '{model.Sku}' already exists for this product");

                var variant = new ProductVariant
                {
                    ProductId = model.ProductId,
                    Sku = model.Sku.ToUpper(),
                    VariantName = model.VariantName,
                    AttributesJson = model.Attributes != null ? JsonSerializer.Serialize(model.Attributes) : null,
                    PriceAdjustment = model.PriceAdjustment,
                    Quantity = model.Quantity,
                    ImageUrl = model.ImageUrl
                };

                await _unitOfWork.Repository<ProductVariant>().AddAsync(variant);
                await _unitOfWork.SaveChangesAsync();

                return variant;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding variant for product ID: {ProductId}", model.ProductId);
                throw;
            }
        }
        public async Task<(bool IsValid, string? Message)> CheckVariantSkuAsync(string sku, int productId, int? excludeVariantId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sku))
                {
                    return (false, "SKU is required");
                }

                var normalizedSku = sku.ToUpper();

                var query = _unitOfWork.Repository<ProductVariant>()
                    .Query()
                    .Where(v => v.Sku == normalizedSku && v.ProductId == productId);

                if (excludeVariantId.HasValue)
                {
                    query = query.Where(v => v.Id != excludeVariantId.Value);
                }

                var exists = await query.AnyAsync();

                return (!exists, exists ? "SKU already exists for this product" : null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking variant SKU uniqueness");
                return (false, ex.Message);
            }
        }
        public async Task UpdateAsync(ProductVariant variant)
        {
            try
            {
                var existing = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variant.Id);
                if (existing == null)
                    throw new InvalidOperationException("Variant not found");

                if (existing.Sku != variant.Sku)
                {
                    var exists = await _unitOfWork.Repository<ProductVariant>()
                        .ExistsAsync(v => v.Sku == variant.Sku && v.ProductId == variant.ProductId && v.Id != variant.Id);

                    if (exists)
                        throw new InvalidOperationException($"Variant with SKU '{variant.Sku}' already exists for this product");
                }

                existing.Sku = variant.Sku.ToUpper();
                existing.VariantName = variant.VariantName;
                existing.AttributesJson = variant.AttributesJson;
                existing.PriceAdjustment = variant.PriceAdjustment;
                existing.Quantity = variant.Quantity;
                existing.ImageUrl = variant.ImageUrl;
                existing.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Repository<ProductVariant>().Update(existing);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating variant ID: {VariantId}", variant.Id);
                throw;
            }
        }

        public async Task DeleteAsync(int variantId)
        {
            try
            {
                var variant = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId);
                if (variant != null)
                {
                    _unitOfWork.Repository<ProductVariant>().Delete(variant);
                    await _unitOfWork.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting variant ID: {VariantId}", variantId);
                throw;
            }
        }

        public async Task<bool> UpdateStockAsync(int variantId, int quantity)
        {
            try
            {
                var variant = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId);
                if (variant == null) return false;

                variant.Quantity = quantity;
                variant.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.Repository<ProductVariant>().Update(variant);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating stock for variant ID: {VariantId}", variantId);
                throw;
            }
        }

        public async Task<bool> BulkUpdateStockAsync(Dictionary<int, int> stockUpdates)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                foreach (var update in stockUpdates)
                {
                    var variant = await _unitOfWork.Repository<ProductVariant>().GetByIdAsync(update.Key);
                    if (variant != null)
                    {
                        variant.Quantity = update.Value;
                        variant.UpdatedAt = DateTime.UtcNow;
                        _unitOfWork.Repository<ProductVariant>().Update(variant);
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                _logger.LogError(ex, "Error bulk updating variant stock");
                throw;
            }
        }

        private ProductVariantViewModel MapToViewModel(ProductVariant variant, decimal basePrice = 0)
        {
            var viewModel = new ProductVariantViewModel
            {
                Id = variant.Id,
                ProductId = variant.ProductId,
                Sku = variant.Sku,
                VariantName = variant.VariantName,
                PriceAdjustment = variant.PriceAdjustment,
                FinalPrice = basePrice + variant.PriceAdjustment,
                Quantity = variant.Quantity,
                ImageUrl = variant.ImageUrl
            };

            if (!string.IsNullOrEmpty(variant.AttributesJson))
            {
                try
                {
                    viewModel.Attributes = JsonSerializer.Deserialize<Dictionary<string, string>>(variant.AttributesJson);
                    viewModel.AttributesJson = variant.AttributesJson;
                }
                catch
                {
                    viewModel.Attributes = new Dictionary<string, string>();
                }
            }

            return viewModel;
        }
    }
}