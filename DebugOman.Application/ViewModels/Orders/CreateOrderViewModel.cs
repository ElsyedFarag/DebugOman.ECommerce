using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Orders
{
    public class CreateOrderViewModel
    {
        public int? CustomerId { get; set; }

        [Required(ErrorMessage = "Cashier is required")]
        public int? CashierId { get; set; }

        [Required(ErrorMessage = "Order date is required")]
        [DataType(DataType.DateTime)]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Source is required")]
        public OrderSource Source { get; set; } = OrderSource.POS;

        [Required(ErrorMessage = "Status is required")]
        public OrderStatus Status { get; set; } = OrderStatus.Draft;

        [Required(ErrorMessage = "Payment method is required")]
        public string PaymentMethod { get; set; } = "Cash";

        [Required(ErrorMessage = "Shipping method is required")]
        public string ShippingMethod { get; set; } = "Standard";

        [Range(0, double.MaxValue, ErrorMessage = "Discount must be positive")]
        public decimal Discount { get; set; } = 0;

        [Range(0, double.MaxValue, ErrorMessage = "Tax must be positive")]
        public decimal Tax { get; set; } = 0;

        [Range(0, double.MaxValue, ErrorMessage = "Shipping cost must be positive")]
        public decimal ShippingCost { get; set; } = 0;

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }

        [StringLength(200, ErrorMessage = "Shipping address cannot exceed 200 characters")]
        public string? ShippingAddress { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "City cannot exceed 50 characters")]
        public string? ShippingCity { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "State cannot exceed 50 characters")]
        public string? ShippingState { get; set; }

        [StringLength(20, ErrorMessage = "Zip code cannot exceed 20 characters")]
        public string? ShippingZipCode { get; set; }

        [Required(ErrorMessage = "At least one product is required")]
        [MinLength(1, ErrorMessage = "At least one product is required")]
        public List<OrderItemViewModel> OrderItems { get; set; } = new List<OrderItemViewModel>();

        // Dropdown Lists
        public List<SelectListItem> Customers { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Cashiers { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Products { get; set; } = new List<SelectListItem>();
    }

}