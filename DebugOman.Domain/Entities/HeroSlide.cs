namespace DebugOman.Domain.Entities
{
    public class HeroSlide
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string Subtitle { get; set; }
        public string Description { get; set; }
        public string ImageUrl { get; set; }

        public string CtaText { get; set; }

        public string CtaLink { get; set; }

        public string Gradient { get; set; }

        public bool IsActive { get; set; } = true;

        public int Order { get; set; }
    }
}
