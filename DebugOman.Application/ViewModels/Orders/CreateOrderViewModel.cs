// ========================
// CreateOrderViewModel.cs
// ========================
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Web.Areas.Admin.ViewModels.Orders
{
    public class CreateOrderViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Order Number")]
        public string? OrderNumber { get; set; }

        [Required]
        [Display(Name = "Order Date")]
        [DataType(DataType.DateTime)]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Order Source")]
        public OrderSource Source { get; set; } = OrderSource.POS;

        [Display(Name = "Customer")]
        public int? CustomerId { get; set; }

        [Display(Name = "Cashier")]
        public int? CashierId { get; set; }

        [Display(Name = "Discount")]
        [DataType(DataType.Currency)]
        [Range(0, 999999.99)]
        public decimal Discount { get; set; }

        [Display(Name = "Tax")]
        [DataType(DataType.Currency)]
        [Range(0, 999999.99)]
        public decimal Tax { get; set; }

        [Display(Name = "Shipping Cost")]
        [DataType(DataType.Currency)]
        [Range(0, 999999.99)]
        public decimal ShippingCost { get; set; }  
        
        [Display(Name = "Total Amount")]
        [DataType(DataType.Currency)]
        [Range(0, 999999.99)]
        public decimal TotalAmount { get; set; }

        [Display(Name = "Notes")]
        [DataType(DataType.MultilineText)]
        [MaxLength(500)]
        public string? Notes { get; set; }

        // Order Items
        public List<OrderItemViewModel> OrderItems { get; set; } = new List<OrderItemViewModel>();

        // Dropdowns
        public List<SelectListItem> Customers { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Cashiers { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Products { get; set; } = new List<SelectListItem>();
    }


    // ========================
    // OrderItemViewModel.cs
    // ========================
    public class OrderItemViewModel
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [Display(Name = "Product Name")]
        public string? ProductName { get; set; }

        [Required]
        [Display(Name = "Quantity")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }

        [Required]
        [Display(Name = "Unit Price")]
        [DataType(DataType.Currency)]
        [Range(0, 999999.99)]
        public decimal UnitPrice { get; set; }

        [Display(Name = "Total Price")]
        [DataType(DataType.Currency)]
        public decimal TotalPrice { get; set; }
    }

    
}