using System.ComponentModel.DataAnnotations;

namespace DebugOman.Application.ViewModels.Suppliers
{
    public class CreateSupplierViewModel
    {
        [Required(ErrorMessage = "Supplier name is required")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 200 characters")]
        [Display(Name = "Supplier Name")]
        public string Name { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Invalid email format")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
        [Display(Name = "Contact Email")]
        public string? ContactEmail { get; set; }

        [Phone(ErrorMessage = "Invalid phone number format")]
        [StringLength(20, ErrorMessage = "Phone cannot exceed 20 characters")]
        [Display(Name = "Contact Phone")]
        public string? ContactPhone { get; set; }

        [StringLength(500, ErrorMessage = "Address cannot exceed 500 characters")]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Display(Name = "Active Supplier")]
        public bool IsActive { get; set; } = true;
    }


    public class UpdateSupplierViewModel : CreateSupplierViewModel
    {
        [Required]
        public int Id { get; set; }

        [Display(Name = "Rating")]
        [Range(0, 5, ErrorMessage = "Rating must be between 0 and 5")]
        public decimal Rating { get; set; }

        [Display(Name = "Delay Count")]
        public int DelayCount { get; set; }

        [Display(Name = "Products Supplied")]
        public int ProductSuppliersCount { get; set; }
    }

    public class SupplierDetailsViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
        public decimal Rating { get; set; }
        public int DelayCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public List<ProductSupplierItemViewModel> Products { get; set; } = new();
        public int TotalProducts { get; set; }
        public decimal AveragePurchasePrice { get; set; }
        public int PrimaryProductsCount { get; set; }
    }

    public class ProductSupplierItemViewModel
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? Sku { get; set; }
        public decimal PurchasePrice { get; set; }
        public int MinimumOrderQuantity { get; set; }
        public int LeadTimeDays { get; set; }
        public bool IsPrimary { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class SupplierProductsViewModel
    {
        public int SupplierId { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public List<ProductSupplierItemViewModel> Products { get; set; } = new();
    }
}