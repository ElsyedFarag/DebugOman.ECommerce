using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Quotations
{

    public class CreateQuotationViewModel
    {
        public CreateQuotationViewModel()
        {
            Items = new List<QuotationItemViewModel>();
            Customers = new List<SelectListItem>();
            Products = new List<SelectListItem>();
            SalesPersons = new List<SelectListItem>();
        }

        public int Id { get; set; }

        [Display(Name = "Quotation Type")]
        public QuotationType Type { get; set; } = QuotationType.Standard;

        [Required]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [Display(Name = "Sales Person")]
        public int? SalesPersonId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Quotation Date")]
        public DateTime QuotationDate { get; set; } = DateTime.Now;

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Valid Until")]
        public DateTime ValidUntil { get; set; } = DateTime.Now.AddDays(30);

        [Display(Name = "Discount Percentage")]
        [Range(0, 100)]
        public decimal DiscountPercentage { get; set; }

        [Display(Name = "Tax Rate")]
        [Range(0, 100)]
        public decimal TaxRate { get; set; } = 15;

        [Display(Name = "Shipping Cost")]
        [Range(0, double.MaxValue)]
        public decimal ShippingCost { get; set; }

        [Display(Name = "Customer Notes")]
        [MaxLength(500)]
        public string? CustomerNotes { get; set; }

        [Display(Name = "Internal Notes")]
        [MaxLength(500)]
        public string? InternalNotes { get; set; }

        [Display(Name = "Terms and Conditions")]
        [MaxLength(1000)]
        public string? TermsAndConditions { get; set; }

        [Display(Name = "Payment Terms")]
        [MaxLength(200)]
        public string? PaymentTerms { get; set; }

        [Display(Name = "Delivery Terms")]
        [MaxLength(200)]
        public string? DeliveryTerms { get; set; }

        [Display(Name = "Delivery Address")]
        [MaxLength(200)]
        public string? DeliveryAddress { get; set; }

        public string? CreatedBy { get; set; }

        // Items
        public List<QuotationItemViewModel> Items { get; set; }

        // Dropdowns
        public List<SelectListItem> Customers { get; set; }
        public List<SelectListItem> Products { get; set; }
        public List<SelectListItem> SalesPersons { get; set; }
    }
}
