using System.ComponentModel.DataAnnotations;
using DebugOman.Domain.Enums;

namespace DebugOman.Application.DTOs.Quotations
{
    public class CreateQuotationDto
    {
        public int? CustomerId { get; set; }

        public bool IsNewCustomer { get; set; }
        public string? NewCustomerName { get; set; }
        public string? NewCustomerEmail { get; set; }
        public string? NewCustomerPhone { get; set; }
        public string? NewCustomerAddress { get; set; }

        public DateTime? ValidUntil { get; set; }
        public string? Notes { get; set; }
        public string? TermsAndConditions { get; set; }
        public decimal? SpecialDiscountPercentage { get; set; }
        public string? SpecialDiscountReason { get; set; }
        public DateTime? FollowUpDate { get; set; }
        public int? TemplateId { get; set; }

        [Required]
        public List<CreateQuotationItemDto> Items { get; set; } = new();
    }
}