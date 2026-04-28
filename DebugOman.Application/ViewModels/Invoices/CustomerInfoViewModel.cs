namespace DebugOman.Application.ViewModels.Invoices
{
    public class CustomerInfoViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
    }
}