using AutoMapper;
using DebugOman.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public abstract class ProductsBaseController : AdminControllerBase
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
        protected readonly IMapper _mapper;
        protected readonly IWebHostEnvironment _webHostEnvironment;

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
            IMapper mapper,
            IWebHostEnvironment webHostEnvironment,
            ILogger logger,
            IProductFeatureService productFeatureService)
            : base(logger)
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
            _mapper = mapper;
            _webHostEnvironment = webHostEnvironment;
            _productFeatureService = productFeatureService;
        }

        // Backward-compatible aliases for split product controllers (migrate gradually).
        protected ILogger _logger => Logger;
        protected string GetCurrentUserId() => CurrentUserId;
        protected string GetCurrentUserName() => CurrentUserName;
    }
}