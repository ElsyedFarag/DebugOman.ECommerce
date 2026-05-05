using AutoMapper;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Mappings
{
    public class ProductMappingProfile : Profile
    {
        public ProductMappingProfile()
        {
            // Product mappings
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.BrandName, opt => opt.MapFrom(src => src.Brand != null ? src.Brand.Name : null))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.Name : null))
                .ForMember(dest => dest.HasActiveDiscount, opt => opt.MapFrom(src => src.HasActiveDiscount()))
                .ForMember(dest => dest.DiscountedPrice, opt => opt.MapFrom(src => src.GetDiscountedPrice()))
                .ForMember(dest => dest.PrimaryImageUrl, opt => opt.MapFrom(src => src.GetPrimaryImageUrl()))
                .ForMember(dest => dest.PrimaryThumbnailUrl, opt => opt.MapFrom(src => src.GetPrimaryThumbnailUrl()))
                .ForMember(dest => dest.StockQuantity, opt => opt.Ignore())
                .ForMember(dest => dest.StockStatus, opt => opt.Ignore())
                .ForMember(dest => dest.AverageRating, opt => opt.Ignore())
                .ForMember(dest => dest.RatingsCount, opt => opt.Ignore())
                .ReverseMap();

            CreateMap<Product, ProductCreateViewModel>()
                .ForMember(dest => dest.CategoriesList, opt => opt.Ignore())
                .ForMember(dest => dest.BrandsList, opt => opt.Ignore())
                .ForMember(dest => dest.ConditionsList, opt => opt.Ignore())
                .ForMember(dest => dest.AddImagesAfterCreate, opt => opt.Ignore())
                .ReverseMap()
                .ForMember(dest => dest.Slug, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Brand, opt => opt.Ignore())
                .ForMember(dest => dest.Category, opt => opt.Ignore())
                .ForMember(dest => dest.Images, opt => opt.Ignore())
                .ForMember(dest => dest.Variants, opt => opt.Ignore())
                .ForMember(dest => dest.Tags, opt => opt.Ignore())
                .ForMember(dest => dest.Inventories, opt => opt.Ignore())
                .ForMember(dest => dest.ProductSuppliers, opt => opt.Ignore())
                .ForMember(dest => dest.Ratings, opt => opt.Ignore());

            CreateMap<Product, ProductUpdateViewModel>()
                .ReverseMap()
                .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.Brand, opt => opt.Ignore())
                .ForMember(dest => dest.Category, opt => opt.Ignore())
                .ForMember(dest => dest.Images, opt => opt.Ignore())
                .ForMember(dest => dest.Variants, opt => opt.Ignore())
                .ForMember(dest => dest.Tags, opt => opt.Ignore())
                .ForMember(dest => dest.Inventories, opt => opt.Ignore())
                .ForMember(dest => dest.ProductSuppliers, opt => opt.Ignore())
                .ForMember(dest => dest.Ratings, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore());

            // ProductImage mappings
            CreateMap<ProductImage, ProductImageViewModel>()
                .ReverseMap()
                .ForMember(dest => dest.ImageFile, opt => opt.Ignore());

            // ProductVariant mappings
            CreateMap<ProductVariant, ProductVariantViewModel>()
                .ForMember(dest => dest.FinalPrice, opt => opt.Ignore())
                .ForMember(dest => dest.Attributes, opt => opt.Ignore())
                .ReverseMap();

            CreateMap<CreateVariantViewModel, ProductVariant>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AttributesJson, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Product, opt => opt.Ignore());

            // ProductPriceHistory mapping
            CreateMap<ProductPriceHistory, ProductPriceHistory>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            // Inventory mapping
            CreateMap<Inventory, Inventory>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AvailableQuantity, opt => opt.Ignore())
                .ForMember(dest => dest.IsLowStock, opt => opt.Ignore())
                .ForMember(dest => dest.IsOutOfStock, opt => opt.Ignore());

            // ProductRating mapping
            CreateMap<ProductRating, ProductRating>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Product, opt => opt.Ignore());

            // ProductSupplier mapping
            CreateMap<ProductSupplier, ProductSupplier>()
                .ForMember(dest => dest.Product, opt => opt.Ignore())
                .ForMember(dest => dest.Supplier, opt => opt.Ignore());

            // ProductTag mapping
            CreateMap<ProductTag, ProductTag>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Product, opt => opt.Ignore());

            // Brand mapping (for reference)
            CreateMap<Brand, Brand>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            // Category mapping (for reference)
            CreateMap<Category, Category>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            // Supplier mapping (for reference)
            CreateMap<Supplier, Supplier>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            // Feature mappings
            CreateMap<ProductFeature, ProductFeatureViewModel>();
            CreateMap<CreateProductFeatureViewModel, ProductFeature>();
            CreateMap<UpdateProductFeatureViewModel, ProductFeature>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Icon, opt => opt.MapFrom(src => src.Icon))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description));

            // Product ProductFeature mappings
            CreateMap<ProductProductFeature, ProductFeatureAssignmentViewModel>()
                .ForMember(dest => dest.FeatureId, opt => opt.MapFrom(src => src.FeatureId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Feature.Name))
                .ForMember(dest => dest.Icon, opt => opt.MapFrom(src => src.Feature.Icon))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Feature.Description))
                .ForMember(dest => dest.Value, opt => opt.MapFrom(src => src.Value));

            // ProductFeatureViewModel to ProductFeatureAssignmentViewModel
            CreateMap<ProductFeatureViewModel, ProductFeatureAssignmentViewModel>()
                .ForMember(dest => dest.FeatureId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Icon, opt => opt.MapFrom(src => src.Icon))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.Value, opt => opt.Ignore()); // Value will be set separately

            // ProductFeatureAssignmentViewModel to ProductFeatureViewModel (reverse)
            CreateMap<ProductFeatureAssignmentViewModel, ProductFeatureViewModel>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.FeatureId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Icon, opt => opt.MapFrom(src => src.Icon))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.Value, opt => opt.MapFrom(src => src.Value));

            // ProductProductFeature to ProductFeatureViewModel
            CreateMap<ProductProductFeature, ProductFeatureViewModel>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.FeatureId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Feature.Name))
                .ForMember(dest => dest.Icon, opt => opt.MapFrom(src => src.Feature.Icon))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Feature.Description))
                .ForMember(dest => dest.Value, opt => opt.MapFrom(src => src.Value));
        }
    }
}