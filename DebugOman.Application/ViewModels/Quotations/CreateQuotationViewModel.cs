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
            QuotationDate = DateTime.Now;
            ValidUntil = DateTime.Now.AddDays(30);
            TaxRate = 15;
            DiscountPercentage = 0;
            ShippingCost = 0;
            Type = QuotationType.Standard;
        }

        // Basic Information
        [Display(Name = "Quotation Type")]
        public QuotationType Type { get; set; }

        [Required(ErrorMessage = "Customer is required")]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [Display(Name = "Sales Person")]
        public int? SalesPersonId { get; set; }

        [Required(ErrorMessage = "Quotation date is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Quotation Date")]
        public DateTime QuotationDate { get; set; }

        [Required(ErrorMessage = "Valid until date is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Valid Until")]
        public DateTime ValidUntil { get; set; }

        // Financial Details
        [Range(0, 100)]
        [Display(Name = "Discount Percentage")]
        public decimal DiscountPercentage { get; set; }

        [Range(0, 100)]
        [Display(Name = "Tax Rate (%)")]
        public decimal TaxRate { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Shipping Cost")]
        public decimal ShippingCost { get; set; }

        // Notes & Terms
        [Display(Name = "Customer Notes")]
        [DataType(DataType.MultilineText)]
        public string? CustomerNotes { get; set; }

        [Display(Name = "Internal Notes")]
        [DataType(DataType.MultilineText)]
        public string? InternalNotes { get; set; }

        [Display(Name = "Terms and Conditions")]
        [DataType(DataType.MultilineText)]
        public string? TermsAndConditions { get; set; }

        [Display(Name = "Payment Terms")]
        public string? PaymentTerms { get; set; }

        [Display(Name = "Delivery Terms")]
        public string? DeliveryTerms { get; set; }

        [Display(Name = "Delivery Address")]
        [DataType(DataType.MultilineText)]
        public string? DeliveryAddress { get; set; }

        // Items
        [Required(ErrorMessage = "At least one item is required")]
        [MinLength(1, ErrorMessage = "At least one item is required")]
        public List<QuotationItemViewModel> Items { get; set; }

        // System fields
        public string? CreatedBy { get; set; }

        // Dropdown lists
        public SelectList? Customers { get; set; }
        public SelectList? SalesPersons { get; set; }
        public SelectList? Products { get; set; }

        // Validation
        public bool IsValidDates => ValidUntil > QuotationDate;

        public decimal CalculateSubtotal()
        {
            return Items?.Sum(i => i.TotalPrice) ?? 0;
        }

        public decimal CalculateDiscountAmount(decimal subtotal)
        {
            return subtotal * (DiscountPercentage / 100);
        }

        public decimal CalculateTaxAmount(decimal amountAfterDiscount)
        {
            return amountAfterDiscount * (TaxRate / 100);
        }

        public decimal CalculateTotal()
        {
            var subtotal = CalculateSubtotal();
            var discount = CalculateDiscountAmount(subtotal);
            var afterDiscount = subtotal - discount;
            var tax = CalculateTaxAmount(afterDiscount);
            return afterDiscount + tax + ShippingCost;
        }
    }
}
