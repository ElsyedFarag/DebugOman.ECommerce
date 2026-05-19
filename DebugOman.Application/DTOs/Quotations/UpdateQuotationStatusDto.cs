using System.ComponentModel.DataAnnotations;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.DTOs.Quotations
{
    public class UpdateQuotationStatusDto
    {
        [Required]
        public QuotationStatus Status { get; set; }

        public string? RejectionReason { get; set; }
        public string? Notes { get; set; }
        public string? ChangeReason { get; set; }
    }
}