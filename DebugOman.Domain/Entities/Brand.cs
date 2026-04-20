using System.ComponentModel.DataAnnotations;

namespace DebugOman.Domain.Entities
{
    public class Brand
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Brand name is required")]
        [MaxLength(150, ErrorMessage = "Brand name cannot exceed 150 characters")]
        public string Name { get; set; }

        [Required]
        [MaxLength(150)]
        [RegularExpression(@"^[a-z0-9-]+$")]
        public string Slug { get; set; }

        [MaxLength(500)]
        public string Logo { get; set; }

        [MaxLength(1000)]
        public string Description { get; set; }

        public bool IsActive { get; set; } = true;

        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
