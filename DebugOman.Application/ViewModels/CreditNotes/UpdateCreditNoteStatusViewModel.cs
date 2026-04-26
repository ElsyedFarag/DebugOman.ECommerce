using DebugOman.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.CreditNotes
{
    public class UpdateCreditNoteStatusViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required]
        public CreditNoteStatus Status { get; set; }

        [MaxLength(500)]
        public string? Note { get; set; }

        [MaxLength(100)]
        public string? ApprovedBy { get; set; }
    }
}