namespace DebugOman.Application.ViewModels.Settings
{
    public class MediaSettingsModel
    {
        public int MaxImageSizeMB { get; set; }
        public string AllowedImageExtensions { get; set; }
        public bool EnableCaching { get; set; }
        public int CacheDurationMinutes { get; set; }
        public int ThumbnailWidth { get; set; }
        public int ThumbnailHeight { get; set; }
        public int ProductImageWidth { get; set; }
        public int ProductImageHeight { get; set; }
    }
}
