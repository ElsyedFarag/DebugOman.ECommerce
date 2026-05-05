namespace DebugOman.Application.DTOs.Products
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public string? Image { get; set; }
        public string Category { get; set; }
        public double Rating { get; set; }
        public int Reviews { get; set; }
        public int Stock { get; set; }
        public string Description { get; set; }
    }
}
