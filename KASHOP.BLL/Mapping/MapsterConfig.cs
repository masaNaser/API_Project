using KASHOP.DAL.Dto.Response;
using KASHOP.DAL.Models;
using Mapster;
using System.Globalization;

namespace KASHOP.BLL.Mapping
{
    public static class MapsterConfig
    {
        public static void MapsterConfigRegister()
        {
            TypeAdapterConfig<Category, CategoryResponse>.NewConfig()
                .Map(dest => dest.User, src => src.CreatedBy != null ? src.CreatedBy.UserName : null)
                .Map(dest => dest.Name, src => src.Translations.FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Name);

            TypeAdapterConfig<Product, ProductListResponse>.NewConfig()
             .Map(dest => dest.Name, src => src.Translations.FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Name)
             .Map(dest => dest.Description, src => src.Translations.FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Description)
             .Map(dest => dest.BrandName, src => src.Brand != null ? src.Brand.Name : null)
             .Map(dest => dest.IsInStock, src => src.Quantity > 0)
             .Map(dest => dest.MainImage, src => $"/Images/{src.MainImage}");

            TypeAdapterConfig<Product, ProductDetailsResponse>.NewConfig()
            .Map(dest => dest.Name, src => src.Translations.FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Name)
            .Map(dest => dest.Description, src => src.Translations.FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Description)
            .Map(dest => dest.BrandName, src => src.Brand != null ? src.Brand.Name : null)
.Map(dest => dest.CategoryName, src =>
    src.Category != null && src.Category.Translations != null? src.Category.Translations.FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Name: null)
.Map(dest => dest.IsInStock, src => src.Quantity > 0)
            .Map(dest => dest.MainImage, src => $"/Images/{src.MainImage}")
            .Map(dest => dest.SubImages, src => src.SubImages != null
               ? src.SubImages.Select(img => $"/Images/{img.ImageUrl}").ToList()
        :      new List<string>());

            TypeAdapterConfig<CartItem, CartItemResponse>.NewConfig()
    .Map(dest => dest.ProductId, src => src.ProductId)
    .Map(dest => dest.ProductName, src =>
        src.Product.Translations
            .FirstOrDefault(t => t.Language == CultureInfo.CurrentUICulture.Name).Name)
    .Map(dest => dest.BasePrice, src => src.Product.BasePrice)
    .Map(dest => dest.Discount, src => src.Product.Discount)
    .Map(dest => dest.FinalPrice, src => src.Product.FinalPrice)
    .Map(dest => dest.Count, src => src.Count)
    .Map(dest => dest.MainImage, src => $"/Images/{src.Product.MainImage}")
    .Map(dest => dest.IsInStock, src => src.Product.Quantity > 0);





            //.Map(dest => dest.Name, src => src.Translations.Where(t => t.Language == MapContext.Current.Parameters["lang"].ToString().Select(t => t.Name).FirstOrDefault());
            //بالكود  الغير معتمد رح نحتاج نرسل اللغة مع كل ريكوست عشان يجيب الترجمة حسب اللغة المرسلة بالريكوست
            //اما بتعديل الجديد رح يجيب اللغة بشكل تلقائي بدون ما نرسل اي قيمة بالريكوست
        }
    }
}