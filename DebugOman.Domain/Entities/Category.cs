namespace DebugOman.Domain.Entities
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        [MaxLength(150)]
        public string Name { get; set; }

        [MaxLength(200)]
        public string? Icon { get; set; }
        
        [MaxLength(200)]
        public string? Color { get; set; }


        [Required]
        [MaxLength(150)]
        [RegularExpression(@"^[a-z0-9-]+$")]
        public string Slug { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        public int? ParentCategoryId { get; set; }

        [ForeignKey(nameof(ParentCategoryId))]
        public virtual Category? ParentCategory { get; set; }

        public virtual ICollection<Category> SubCategories { get; set; } = new List<Category>();
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
