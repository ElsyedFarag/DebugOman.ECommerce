using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace DebugOman.Application.Services
{
    public class HeroSlideService : IHeroSlideService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly string _uploadsFolder;

        public HeroSlideService(IUnitOfWork unitOfWork, IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _uploadsFolder = configuration["UploadSettings:HeroSlidesPath"] ?? "wwwroot/uploads/hero-slides/";
        }

        public async Task<IEnumerable<HeroSlide>> GetActiveSlidesAsync()
        {
            var slides = await _unitOfWork.Repository<HeroSlide>()
                .GetAllAsync(predicate: s => s.IsActive);

            return slides.OrderBy(s => s.Order);
        }

        public async Task<IEnumerable<HeroSlide>> GetAllAsync()
        {
            var slides = await _unitOfWork.Repository<HeroSlide>().GetAllAsync();
            return slides.OrderBy(s => s.Order);
        }

        public async Task<HeroSlide> GetByIdAsync(int id)
        {
            var slide = await _unitOfWork.Repository<HeroSlide>().GetByIdAsync(id);

            if (slide == null)
                throw new KeyNotFoundException($"HeroSlide with ID {id} not found.");

            return slide;
        }

        public async Task<HeroSlide> CreateAsync(HeroSlide slide, IFormFile? imageFile = null)
        {
            // رفع الصورة إذا وجدت
            if (imageFile != null && imageFile.Length > 0)
            {
                slide.ImageUrl = await SaveImageAsync(imageFile);
            }

            await _unitOfWork.Repository<HeroSlide>().AddAsync(slide);
            await _unitOfWork.SaveChangesAsync();
            return slide;
        }

        public async Task UpdateAsync(HeroSlide slide, IFormFile? imageFile = null)
        {
            var existing = await _unitOfWork.Repository<HeroSlide>().GetByIdAsync(slide.Id);

            if (existing == null)
                throw new KeyNotFoundException($"HeroSlide with ID {slide.Id} not found.");

            // رفع الصورة الجديدة إذا وجدت
            if (imageFile != null && imageFile.Length > 0)
            {
                // حذف الصورة القديمة إذا كانت موجودة
                if (!string.IsNullOrEmpty(existing.ImageUrl) && !existing.ImageUrl.StartsWith("http"))
                {
                    DeleteOldImage(existing.ImageUrl);
                }
                slide.ImageUrl = await SaveImageAsync(imageFile);
            }
            else
            {
                // الاحتفاظ بالصورة القديمة إذا لم يتم رفع صورة جديدة
                slide.ImageUrl = existing.ImageUrl;
            }

            existing.Title = slide.Title;
            existing.Subtitle = slide.Subtitle;
            existing.Description = slide.Description;
            existing.ImageUrl = slide.ImageUrl;
            existing.CtaText = slide.CtaText;
            existing.CtaLink = slide.CtaLink;
            existing.Gradient = slide.Gradient;
            existing.Order = slide.Order;
            existing.IsActive = slide.IsActive;

            _unitOfWork.Repository<HeroSlide>().Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var slide = await _unitOfWork.Repository<HeroSlide>().GetByIdAsync(id);

            if (slide == null)
                throw new KeyNotFoundException($"HeroSlide with ID {id} not found.");

            // حذف الصورة من السيرفر
            if (!string.IsNullOrEmpty(slide.ImageUrl) && !slide.ImageUrl.StartsWith("http"))
            {
                DeleteOldImage(slide.ImageUrl);
            }

            _unitOfWork.Repository<HeroSlide>().Delete(slide);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task ToggleActiveAsync(int id)
        {
            var slide = await _unitOfWork.Repository<HeroSlide>().GetByIdAsync(id);

            if (slide == null)
                throw new KeyNotFoundException($"HeroSlide with ID {id} not found.");

            slide.IsActive = !slide.IsActive;

            _unitOfWork.Repository<HeroSlide>().Update(slide);
            await _unitOfWork.SaveChangesAsync();
        }

        #region Private Helper Methods

        private async Task<string> SaveImageAsync(IFormFile imageFile)
        {
            // إنشاء المجلد إذا لم يكن موجوداً
            var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), _uploadsFolder);
            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            // إنشاء اسم فريد للصورة
            var fileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(imageFile.FileName)}";
            var filePath = Path.Combine(uploadPath, fileName);

            // حفظ الصورة
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            // إرجاع المسار النسبي للصورة
            return $"/{_uploadsFolder.Replace("wwwroot/", "")}{fileName}";
        }

        private void DeleteOldImage(string imageUrl)
        {
            try
            {
                // تحويل المسار النسبي إلى مسار فعلي
                var relativePath = imageUrl.TrimStart('/');
                var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                // تسجيل الخطأ ولكن لا نمنع عملية الحذف
                Console.WriteLine($"Error deleting old image: {ex.Message}");
            }
        }

        #endregion
    }
}