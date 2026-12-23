using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Images;

public static class ImagesServiceCollectionExtensions
{
    private const string UserAgentConfigurationKey = "Ingestion:UserAgent";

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
        services.AddHttpClient(StoredPictureStore.HttpClientName, client =>
        {
            if (configuration[UserAgentConfigurationKey] is { Length: > 0 } userAgent)
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation(HeaderNames.UserAgent, userAgent);
            }
        }).RemoveAllLoggers();
        services.TryAddSingleton<StoredPictureStore>();
        services.AddBackgroundJob<StoredPictureJob>();
        services.TryAddSingleton<IItemPictureColour, ItemPictureColour>();
        services.TryAddSingleton<IItemPictureEdges, ItemPictureEdges>();
        return services;
    }
}
