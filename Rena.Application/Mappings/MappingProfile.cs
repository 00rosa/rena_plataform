using AutoMapper;
using Rena.Application.DTOs.Products;
using Rena.Domain.Entities;
using Rena.Domain.Enums;

namespace Rena.Application.Common.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // CreateProductDto → Product
        CreateMap<CreateProductDto, Product>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Images, opt => opt.Ignore())
            .ForMember(dest => dest.User, opt => opt.Ignore())
            .ForMember(dest => dest.Category, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => ProductStatus.Available))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());

        // UpdateProductDto → Product (mapeo condicional para campos opcionales)
        CreateMap<UpdateProductDto, Product>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Images, opt => opt.Ignore())
            .ForMember(dest => dest.User, opt => opt.Ignore())
            .ForMember(dest => dest.Category, opt => opt.Ignore())
            .ForMember(dest => dest.UserId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) =>
                srcMember != null && !IsDefaultValue(srcMember)));

        // Product → ProductDto
        CreateMap<Product, ProductDto>()
            .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src =>
                src.Category != null ? src.Category.Name : string.Empty))
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src =>
                src.User != null ? src.User.Name : string.Empty))
            .ForMember(dest => dest.ImageUrls, opt => opt.MapFrom(src =>
                src.Images != null
                    ? src.Images.OrderBy(i => i.SortOrder).Select(i => i.ImageUrl).ToList()
                    : new List<string>()));
    }

    private static bool IsDefaultValue(object value)
    {
        if (value == null) return true;

        var type = value.GetType();

        if (type == typeof(string))
            return string.IsNullOrEmpty((string)value);

        if (type.IsValueType)
            return value.Equals(Activator.CreateInstance(type));

        return false;
    }
}