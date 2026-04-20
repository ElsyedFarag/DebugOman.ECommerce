using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.Interfaces
{
    public interface IProductImageService
    {
        Task<IEnumerable<ProductImage>> GetByProductIdAsync(int productId);
        Task<ProductImage?> GetByIdAsync(int imageId);
        Task<bool> AddImageAsync(int productId, IFormFile imageFile, string uploadsFolder, string altText, bool isPrimary, int displayOrder);
        Task<IEnumerable<ProductImage>> AddImagesAsync(int productId, IFormFileCollection imageFiles, string uploadsFolder, string? globalAltText, bool setFirstAsPrimary);
        Task<bool> SetPrimaryImageAsync(int productId, int imageId);
        Task<bool> UpdateAltTextAsync(int imageId, string altText);
        Task<bool> DeleteImageAsync(int imageId);
        Task<bool> DeleteImageWithFileAsync(int imageId, string filePath);
        Task<int> BulkDeleteImagesAsync(IEnumerable<int> imageIds, int productId, string webRootPath);
    }
}
