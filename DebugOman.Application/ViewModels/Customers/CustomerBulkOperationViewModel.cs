using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerBulkOperationViewModel
    {
        [Display(Name = "Selected Customers")]
        public List<int> SelectedCustomerIds { get; set; } = new();

        [Display(Name = "Operation Type")]
        public BulkOperationType OperationType { get; set; }

        [Display(Name = "Set Active Status")]
        public bool? SetActive { get; set; }

        [Display(Name = "Set Verified Status")]
        public bool? SetVerified { get; set; }

        [Display(Name = "Add Note")]
        public string? BulkNote { get; set; }

        [Display(Name = "Send Email")]
        public bool SendEmailNotification { get; set; }

        [Display(Name = "Email Subject")]
        public string? EmailSubject { get; set; }

        [Display(Name = "Email Message")]
        [DataType(DataType.MultilineText)]
        public string? EmailMessage { get; set; }
    }
}