namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerImportPreviewViewModel
    {
        public int RowNumber { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public bool IsValid { get; set; }
        public string? ValidationErrors { get; set; }
        public bool WillBeUpdated { get; set; }

    }
}