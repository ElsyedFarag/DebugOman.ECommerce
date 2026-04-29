using DebugOman.Application.ViewModels.Products;
using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.Interfaces
{
    public interface IProductImageService
    {
        // Get Operations
        Task<IEnumerable<ProductImageViewModel>> GetByProductIdAsync(int productId);
        Task<ProductImageViewModel?> GetByIdAsync(int imageId);

        // Add Operations
        Task<bool> AddImageAsync(int productId, IFormFile imageFile, string uploadsFolder, string altText, bool isPrimary, int displayOrder);
        Task<IEnumerable<ProductImageViewModel>> AddImagesAsync(int productId, List<IFormFile> imageFiles, string uploadsFolder, string? globalAltText, bool setFirstAsPrimary);

        // Update Operations
        Task<bool> SetPrimaryImageAsync(int productId, int imageId);
        Task<bool> UpdateAltTextAsync(int imageId, string altText);
        Task<bool> ReorderImagesAsync(int productId, Dictionary<int, int> orderMap);

        // Delete Operations
        Task<bool> DeleteImageAsync(int imageId);
        Task<bool> DeleteImageWithFileAsync(int imageId, string filePath);
        Task<int> BulkDeleteImagesAsync(IEnumerable<int> imageIds, int productId, string webRootPath);
    }
}