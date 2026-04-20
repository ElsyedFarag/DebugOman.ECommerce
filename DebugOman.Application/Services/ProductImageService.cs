using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.Services
{
    public class ProductImageService : IProductImageService
    {
        private readonly IUnitOfWork _unitOfWork;
        private static readonly string[] _allowedExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp"];
        private const int MaxFileSize = 5 * 1024 * 1024;

        public ProductImageService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<ProductImage>> GetByProductIdAsync(int productId)
            => await _unitOfWork.Repository<ProductImage>().GetAllAsync(i => i.ProductId == productId, q => q.OrderBy(i => i.DisplayOrder), asNoTracking: true);

        public async Task<ProductImage?> GetByIdAsync(int imageId)
            => await _unitOfWork.Repository<ProductImage>().FirstOrDefaultAsync(i => i.Id == imageId, asNoTracking: true);

        public async Task<bool> AddImageAsync(int productId, IFormFile imageFile, string uploadsFolder, string altText, bool isPrimary, int displayOrder)
        {
            if (imageFile is null || imageFile.Length == 0) throw new Exception("Please select a valid image file");
            var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!_allowedExtensions.Contains(fileExtension)) throw new Exception("Only JPG, JPEG, PNG, GIF, and WEBP files are allowed");
            if (imageFile.Length > MaxFileSize) throw new Exception("File size cannot exceed 5MB");

            var uniqueFileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create)) await imageFile.CopyToAsync(fileStream);

            var imageUrl = $"/uploads/products/{uniqueFileName}";
            var image = new ProductImage
            {
                ProductId = productId,
                ImageUrl = imageUrl,
                AltText = string.IsNullOrEmpty(altText) ? Path.GetFileNameWithoutExtension(imageFile.FileName) : altText,
                IsPrimary = isPrimary,
                DisplayOrder = displayOrder,
                FileName = imageFile.FileName,
                FileSize = imageFile.Length,
                ContentType = imageFile.ContentType
            };

            if (isPrimary) await SetPrimaryImageAsync(productId, 0);

            await _unitOfWork.Repository<ProductImage>().AddAsync(image);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<ProductImage>> AddImagesAsync(int productId, IFormFileCollection imageFiles, string uploadsFolder, string? globalAltText, bool setFirstAsPrimary)
        {
            var uploadedImages = new List<ProductImage>();
            var existingImages = await GetByProductIdAsync(productId);
            var nextOrder = existingImages.Any() ? existingImages.Max(i => i.DisplayOrder) + 1 : 0;

            for (int i = 0; i < imageFiles.Count; i++)
            {
                var file = imageFiles[i];
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!_allowedExtensions.Contains(fileExtension)) throw new Exception($"File {file.FileName} has an invalid extension");
                if (file.Length > MaxFileSize) throw new Exception($"File {file.FileName} exceeds the maximum size of 5MB");

                var uniqueFileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var fileStream = new FileStream(filePath, FileMode.Create)) await file.CopyToAsync(fileStream);

                var imageUrl = $"/uploads/products/{uniqueFileName}";
                var isPrimary = setFirstAsPrimary && i == 0 && !existingImages.Any();
                var altText = globalAltText ?? Path.GetFileNameWithoutExtension(file.FileName);

                var image = new ProductImage
                {
                    ProductId = productId,
                    ImageUrl = imageUrl,
                    AltText = altText,
                    IsPrimary = isPrimary,
                    DisplayOrder = nextOrder + i,
                    FileName = file.FileName,
                    FileSize = file.Length,
                    ContentType = file.ContentType
                };
                uploadedImages.Add(image);
                await _unitOfWork.Repository<ProductImage>().AddAsync(image);
            }

            await _unitOfWork.SaveChangesAsync();
            return uploadedImages;
        }

        public async Task<bool> SetPrimaryImageAsync(int productId, int imageId)
        {
            var images = await _unitOfWork.Repository<ProductImage>().GetAllAsync(i => i.ProductId == productId);
            foreach (var image in images)
            {
                image.IsPrimary = image.Id == imageId;
                _unitOfWork.Repository<ProductImage>().Update(image);
            }
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateAltTextAsync(int imageId, string altText)
        {
            var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
            if (image is null) return false;
            image.AltText = altText;
            _unitOfWork.Repository<ProductImage>().Update(image);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteImageAsync(int imageId)
        {
            var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
            if (image is null) return false;
            _unitOfWork.Repository<ProductImage>().Delete(image);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteImageWithFileAsync(int imageId, string filePath)
        {
            var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
            if (image is null) return false;
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath)) File.Delete(filePath);
            _unitOfWork.Repository<ProductImage>().Delete(image);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<int> BulkDeleteImagesAsync(IEnumerable<int> imageIds, int productId, string webRootPath)
        {
            var images = await _unitOfWork.Repository<ProductImage>().GetAllAsync(i => i.ProductId == productId && imageIds.Contains(i.Id));
            var count = 0;
            foreach (var image in images)
            {
                var filePath = Path.Combine(webRootPath, image.ImageUrl.TrimStart('/'));
                if (File.Exists(filePath)) File.Delete(filePath);
                _unitOfWork.Repository<ProductImage>().Delete(image);
                count++;
            }
            await _unitOfWork.SaveChangesAsync();
            return count;
        }
    }
}
