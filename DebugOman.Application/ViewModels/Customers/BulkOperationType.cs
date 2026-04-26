using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Customers
{
    public enum BulkOperationType
    {
        [Display(Name = "Activate Customers")]
        Activate,

        [Display(Name = "Deactivate Customers")]
        Deactivate,

        [Display(Name = "Verify Customers")]
        Verify,

        [Display(Name = "Unverify Customers")]
        Unverify,

        [Display(Name = "Delete Customers")]
        Delete,

        [Display(Name = "Export Selected")]
        Export,

        [Display(Name = "Send Email")]
        SendEmail,

        [Display(Name = "Add Note")]
        AddNote
    }
}