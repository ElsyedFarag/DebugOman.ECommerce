using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    [Area("Admin")]
    public abstract class ProductsBaseController : Controller
    {
        protected readonly IProductCoreService _productCoreService;
        protected readonly IInventoryService _inventoryService;
        protected readonly IProductImageService _imageService;
        protected readonly IProductRatingService _ratingService;
        protected readonly IProductVariantService _variantService;
        protected readonly IProductTagService _tagService;
        protected readonly IProductFeatureService _productFeatureService;
        protected readonly IProductPricingService _pricingService;
        protected readonly IProductSupplierService _productSupplierService;
        protected readonly ICategoryService _categoryService;
        protected readonly IBrandService _brandService;
        protected readonly ISupplierService _supplierService;
        protected readonly IAuditLogService _auditLogService;
        protected readonly IMapper _mapper;
        protected readonly IWebHostEnvironment _webHostEnvironment;
        protected readonly ILogger<ProductsBaseController> _logger;

        protected ProductsBaseController(
            IProductCoreService productCoreService,
            IInventoryService inventoryService,
            IProductImageService imageService,
            IProductRatingService ratingService,
            IProductVariantService variantService,
            IProductTagService tagService,
            IProductPricingService pricingService,
            IProductSupplierService productSupplierService,
            ICategoryService categoryService,
            IBrandService brandService,
            ISupplierService supplierService,
            IAuditLogService auditLogService,
            IMapper mapper,
            IWebHostEnvironment webHostEnvironment,
            ILogger<ProductsBaseController> logger,
            IProductFeatureService productFeatureService)
        {
            _productCoreService = productCoreService;
            _inventoryService = inventoryService;
            _imageService = imageService;
            _ratingService = ratingService;
            _variantService = variantService;
            _tagService = tagService;
            _pricingService = pricingService;
            _productSupplierService = productSupplierService;
            _categoryService = categoryService;
            _brandService = brandService;
            _supplierService = supplierService;
            _auditLogService = auditLogService;
            _mapper = mapper;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
            _productFeatureService = productFeatureService;
        }

        protected string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
        }

        protected string GetCurrentUserName()
        {
            return User.Identity?.Name ?? "System";
        }
    }
}