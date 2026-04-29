using Microsoft.AspNetCore.Http;

namespace DebugOman.Domain.Entities
{
    public class ProductImage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [Required(ErrorMessage = "Image URL is required")]
        [MaxLength(500)]
        [Url(ErrorMessage = "Invalid URL format")]
        public string ImageUrl { get; set; } = string.Empty;

        [MaxLength(500)]
        [Url(ErrorMessage = "Invalid URL format")]
        public string? ThumbnailUrl { get; set; }

        [MaxLength(500)]
        [Url(ErrorMessage = "Invalid URL format")]
        public string? MediumUrl { get; set; }

        [MaxLength(200)]
        public string? AltText { get; set; }

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; }

        public bool IsPrimary { get; set; }

        [NotMapped]
        public IFormFile? ImageFile { get; set; }

        public string? FileName { get; set; }
        public long? FileSize { get; set; }
        public string? ContentType { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}