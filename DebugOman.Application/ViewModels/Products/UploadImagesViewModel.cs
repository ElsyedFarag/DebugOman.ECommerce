using Microsoft.AspNetCore.Http;

namespace DebugOman.Application.ViewModels.Products
{
    public class UploadImagesViewModel
    {
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public List<IFormFile> Images { get; set; } = new();
        public string? GlobalAltText { get; set; }
        public bool SetFirstAsPrimary { get; set; } = true;
    }
}