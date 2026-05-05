namespace DebugOman.Domain.Entities
{
    public class Banner
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string Subtitle { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string ImageUrl { get; set; } = null!;

        public string ButtonText { get; set; } = null!;

        public string ButtonLink { get; set; } = null!;

        public string Gradient { get; set; } = null!; // from-indigo-600 to-pink-600

        public bool IsActive { get; set; } = true;

        public int Order { get; set; }
    }
}
