using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Features.Images;

public static class ImagesServiceCollectionExtensions
{
    public static IServiceCollection AddImages(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemImageOptions>()
            .Bind(configuration.GetSection(ItemImageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<IItemImageUrlProvider, ItemImageUrlProvider>();
        services.TryAddSingleton<IItemPictureColour, ItemPictureColour>();
        services.TryAddSingleton<IItemPictureEdges, ItemPictureEdges>();
        return services;
    }
}
