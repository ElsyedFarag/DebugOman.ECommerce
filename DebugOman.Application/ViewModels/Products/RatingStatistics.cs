namespace DebugOman.Application.ViewModels.Products
{
    public class RatingStatistics
    {
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
        public int OneStarCount { get; set; }
        public int TwoStarCount { get; set; }
        public int ThreeStarCount { get; set; }
        public int FourStarCount { get; set; }
        public int FiveStarCount { get; set; }
    }
}