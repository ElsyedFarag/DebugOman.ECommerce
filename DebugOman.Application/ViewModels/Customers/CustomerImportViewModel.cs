using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerImportViewModel
    {
        [Required(ErrorMessage = "Please select a file to import")]
        [Display(Name = "Excel/CSV File")]
        [DataType(DataType.Upload)]
        public IFormFile? ImportFile { get; set; }

        [Display(Name = "Update existing customers")]
        public bool UpdateExisting { get; set; } = false;

        [Display(Name = "Send welcome email")]
        public bool SendWelcomeEmail { get; set; } = false;

        [Display(Name = "Default status")]
        public bool DefaultIsActive { get; set; } = true;

        [Display(Name = "Default verification")]
        public bool DefaultIsVerified { get; set; } = false;

        public List<CustomerImportPreviewViewModel> PreviewData { get; set; } = new();
    }
}