using AutoMapper;
using DebugOman.Application.ViewModels.Products;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Mappings
{
    public class ProductMappingProfile : Profile
    {
        public ProductMappingProfile()
        {
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.BrandName, opt => opt.MapFrom(src => src.Brand != null ? src.Brand.Name : null))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.Name : null))
                .ForMember(dest => dest.PrimaryImageUrl, opt => opt.MapFrom(src => src.Images.FirstOrDefault(i => i.IsPrimary) != null ? src.Images.First(i => i.IsPrimary).ImageUrl : null))
                .ForMember(dest => dest.PrimaryImageThumbnailUrl, opt => opt.MapFrom(src => src.Images.FirstOrDefault(i => i.IsPrimary) != null ? src.Images.First(i => i.IsPrimary).ThumbnailUrl : null))
                .ForMember(dest => dest.HasActiveDiscount, opt => opt.MapFrom(src => src.HasActiveDiscount()))
                .ForMember(dest => dest.DiscountedPrice, opt => opt.MapFrom(src => src.GetDiscountedPrice()))
                .ForMember(dest => dest.StockQuantity, opt => opt.MapFrom(src => src.GetTotalAvailableStock()))
                .ForMember(dest => dest.StockStatus, opt => opt.MapFrom(src => src.GetStockStatus().ToString()))
                .ForMember(dest => dest.IsPreOrderAvailable, opt => opt.MapFrom(src => src.AllowPreOrder))
                .ForMember(dest => dest.IsBackOrderAvailable, opt => opt.MapFrom(src => src.AllowBackOrder))
                .ForMember(dest => dest.AverageRating, opt => opt.Ignore())
                .ForMember(dest => dest.RatingsCount, opt => opt.Ignore());

            CreateMap<ProductCreateViewModel, Product>()
                .ForMember(dest => dest.Slug, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.Images, opt => opt.Ignore())
                .ForMember(dest => dest.Variants, opt => opt.Ignore())
                .ForMember(dest => dest.Tags, opt => opt.Ignore())
                .ForMember(dest => dest.Inventories, opt => opt.Ignore())
                .ForMember(dest => dest.ProductSuppliers, opt => opt.Ignore())
                .ForMember(dest => dest.Ratings, opt => opt.Ignore());

            CreateMap<ProductUpdateViewModel, Product>()
                .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore());

            CreateMap<Product, ProductUpdateViewModel>();
            CreateMap<ProductImage, ProductImageViewModel>();
            CreateMap<ProductVariant, ProductVariantViewModel>();
        }
    }
}