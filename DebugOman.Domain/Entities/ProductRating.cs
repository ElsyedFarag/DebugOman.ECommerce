namespace DebugOman.Domain.Entities
{
    public class ProductRating
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }


        [Required]
        public int ProductId { get; set; }
        public Product Product {get; set; }

        [Range(1, 5, ErrorMessage = "Stars must be between 1 and 5")]
        public int Stars { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }

        [MaxLength(200)]
        public string? ReviewerName { get; set; }

        public bool VerifiedPurchase { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}