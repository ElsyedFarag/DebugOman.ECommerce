using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using DebugOman.Application.Interfaces;
using AutoMapper;
using Microsoft.Extensions.Logging;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.Services
{
    public class ProductImageService : IProductImageService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<ProductImageService> _logger;
        private static readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const int MaxFileSize = 5 * 1024 * 1024;
        private const int ThumbnailWidth = 200;
        private const int MediumWidth = 800;

        public ProductImageService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<ProductImageService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IEnumerable<ProductImageViewModel>> GetByProductIdAsync(int productId)
        {
            try
            {
                var images = await _unitOfWork.Repository<ProductImage>()
                    .GetAllAsync(i => i.ProductId == productId, q => q.OrderBy(i => i.DisplayOrder), asNoTracking: true);
                return _mapper.Map<IEnumerable<ProductImageViewModel>>(images);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting images for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<ProductImageViewModel?> GetByIdAsync(int imageId)
        {
            try
            {
                var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
                return image == null ? null : _mapper.Map<ProductImageViewModel>(image);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting image by ID: {ImageId}", imageId);
                throw;
            }
        }

        public async Task<bool> AddImageAsync(int productId,  IFormFile imageFile, string uploadsFolder, string altText, bool isPrimary, int displayOrder)
        {
            try
            {
                ValidateImageFile(imageFile);

                var uniqueFileName = GenerateUniqueFileName(imageFile.FileName);
                var (imageUrl, thumbnailUrl, mediumUrl) = await SaveImageFile(imageFile, uploadsFolder, uniqueFileName);

                var image = new ProductImage
                {
                    ProductId = productId,
                    ImageUrl = imageUrl,
                    ThumbnailUrl = thumbnailUrl,
                    MediumUrl = mediumUrl,
                    AltText = string.IsNullOrEmpty(altText) ? Path.GetFileNameWithoutExtension(imageFile.FileName) : altText,
                    IsPrimary = isPrimary,
                    DisplayOrder = displayOrder,
                    FileName = imageFile.FileName,
                    FileSize = imageFile.Length,
                    ContentType = imageFile.ContentType
                };

                if (isPrimary)
                    await SetPrimaryImageAsync(productId, 0);

                await _unitOfWork.Repository<ProductImage>().AddAsync(image);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding image for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<IEnumerable<ProductImageViewModel>> AddImagesAsync(int productId, List<IFormFile> imageFiles, string uploadsFolder, string? globalAltText, bool setFirstAsPrimary)
        {
            try
            {
                var uploadedImages = new List<ProductImage>();
                var existingImages = await GetByProductIdAsync(productId);
                var nextOrder = existingImages.Any() ? existingImages.Max(i => i.DisplayOrder) + 1 : 0;

                for (int i = 0; i < imageFiles.Count; i++)
                {
                    var file = imageFiles[i];
                    ValidateImageFile(file);

                    var uniqueFileName = GenerateUniqueFileName(file.FileName);
                    var (imageUrl, thumbnailUrl, mediumUrl) = await SaveImageFile(file, uploadsFolder, uniqueFileName);

                    var isPrimary = setFirstAsPrimary && i == 0 && !existingImages.Any(i => i.IsPrimary);
                    var altText = globalAltText ?? Path.GetFileNameWithoutExtension(file.FileName);

                    var image = new ProductImage
                    {
                        ProductId = productId,
                        ImageUrl = imageUrl,
                        ThumbnailUrl = thumbnailUrl,
                        MediumUrl = mediumUrl,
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
                return _mapper.Map<IEnumerable<ProductImageViewModel>>(uploadedImages);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding multiple images for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> SetPrimaryImageAsync(int productId, int imageId)
        {
            try
            {
                var images = await _unitOfWork.Repository<ProductImage>()
                    .GetAllAsync(i => i.ProductId == productId);

                foreach (var image in images)
                {
                    image.IsPrimary = image.Id == imageId;
                    _unitOfWork.Repository<ProductImage>().Update(image);
                }

                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting primary image for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> UpdateAltTextAsync(int imageId, string altText)
        {
            try
            {
                var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
                if (image == null) return false;

                image.AltText = altText;
                _unitOfWork.Repository<ProductImage>().Update(image);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating alt text for image ID: {ImageId}", imageId);
                throw;
            }
        }

        public async Task<bool> DeleteImageAsync(int imageId)
        {
            try
            {
                var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
                if (image == null) return false;

                _unitOfWork.Repository<ProductImage>().Delete(image);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting image ID: {ImageId}", imageId);
                throw;
            }
        }

        public async Task<bool> DeleteImageWithFileAsync(int imageId, string filePath)
        {
            try
            {
                var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(imageId);
                if (image == null) return false;

                // Delete physical files
                if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                    File.Delete(filePath);

                // Delete thumbnail and medium versions
                var thumbnailPath = Path.Combine(Path.GetDirectoryName(filePath)!, "thumb", Path.GetFileName(filePath));
                var mediumPath = Path.Combine(Path.GetDirectoryName(filePath)!, "medium", Path.GetFileName(filePath));

                if (File.Exists(thumbnailPath)) File.Delete(thumbnailPath);
                if (File.Exists(mediumPath)) File.Delete(mediumPath);

                _unitOfWork.Repository<ProductImage>().Delete(image);
                await _unitOfWork.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting image with file for ID: {ImageId}", imageId);
                throw;
            }
        }

        public async Task<int> BulkDeleteImagesAsync(IEnumerable<int> imageIds, int productId, string webRootPath)
        {
            try
            {
                var images = await _unitOfWork.Repository<ProductImage>()
                    .GetAllAsync(i => i.ProductId == productId && imageIds.Contains(i.Id));

                var count = 0;
                foreach (var image in images)
                {
                    var filePath = Path.Combine(webRootPath, image.ImageUrl.TrimStart('/'));
                    if (File.Exists(filePath)) File.Delete(filePath);

                    var thumbnailPath = Path.Combine(webRootPath, image.ThumbnailUrl?.TrimStart('/') ?? "");
                    if (File.Exists(thumbnailPath)) File.Delete(thumbnailPath);

                    var mediumPath = Path.Combine(webRootPath, image.MediumUrl?.TrimStart('/') ?? "");
                    if (File.Exists(mediumPath)) File.Delete(mediumPath);

                    _unitOfWork.Repository<ProductImage>().Delete(image);
                    count++;
                }

                await _unitOfWork.SaveChangesAsync();
                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error bulk deleting images for product ID: {ProductId}", productId);
                throw;
            }
        }

        public async Task<bool> ReorderImagesAsync(int productId, Dictionary<int, int> orderMap)
        {
            try
            {
                foreach (var item in orderMap)
                {
                    var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(item.Key);
                    if (image != null && image.ProductId == productId)
                    {
                        image.DisplayOrder = item.Value;
                        _unitOfWork.Repository<ProductImage>().Update(image);
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering images for product ID: {ProductId}", productId);
                throw;
            }
        }

        private void ValidateImageFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Please select a valid image file");

            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!_allowedExtensions.Contains(fileExtension))
                throw new ArgumentException("Only JPG, JPEG, PNG, GIF, and WEBP files are allowed");

            if (file.Length > MaxFileSize)
                throw new ArgumentException($"File size cannot exceed {MaxFileSize / 1024 / 1024}MB");
        }

        private string GenerateUniqueFileName(string originalFileName)
        {
            var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
            return $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{extension}";
        }

        private async Task<(string Original, string Thumbnail, string Medium)> SaveImageFile(IFormFile file, string uploadsFolder, string uniqueFileName)
        {
            // Create directories
            var originalFolder = Path.Combine(uploadsFolder, "original");
            var thumbFolder = Path.Combine(uploadsFolder, "thumb");
            var mediumFolder = Path.Combine(uploadsFolder, "medium");

            Directory.CreateDirectory(originalFolder);
            Directory.CreateDirectory(thumbFolder);
            Directory.CreateDirectory(mediumFolder);

            // Save original
            var originalPath = Path.Combine(originalFolder, uniqueFileName);
            using (var fileStream = new FileStream(originalPath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Create and save thumbnail
            var thumbPath = Path.Combine(thumbFolder, uniqueFileName);
            using (var image = Image.Load(originalPath))
            {
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(ThumbnailWidth, 0),
                    Mode = ResizeMode.Max
                }));
                await image.SaveAsync(thumbPath);
            }

            // Create and save medium version
            var mediumPath = Path.Combine(mediumFolder, uniqueFileName);
            using (var image = Image.Load(originalPath))
            {
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(MediumWidth, 0),
                    Mode = ResizeMode.Max
                }));
                await image.SaveAsync(mediumPath);
            }

            var imageUrl = $"/uploads/products/original/{uniqueFileName}";
            var thumbnailUrl = $"/uploads/products/thumb/{uniqueFileName}";
            var mediumUrl = $"/uploads/products/medium/{uniqueFileName}";

            return (imageUrl, thumbnailUrl, mediumUrl);
        }
    }
}