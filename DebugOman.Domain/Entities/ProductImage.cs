using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DebugOman.Domain.Entities
{
    public class ProductImage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual Product Product { get; set; }

        [Required(ErrorMessage = "Image URL is required")]
        [MaxLength(500)]
        [Url(ErrorMessage = "Invalid URL format")]
        public string ImageUrl { get; set; }

        [MaxLength(200)]
        public string AltText { get; set; }

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; }

        public bool IsPrimary { get; set; }

        [NotMapped]
        public IFormFile? ImageFile { get; set; }

        public string? FileName { get; set; }

        public long? FileSize { get; set; }

        public string? ContentType { get; set; }
    }
}
