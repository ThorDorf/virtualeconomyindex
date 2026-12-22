using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

public static class UpdatesListServiceCollectionExtensions
{
    /// <summary>Registers the options, the tiles, the footer entry and the sitemap entry of the update list.</summary>
    public static IServiceCollection AddUpdatesList(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services
            .AddOptions<UpdatesListOptions>()
            .Bind(configuration.GetSection(UpdatesListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<UpdateTiles>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, UpdatesNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, UpdatesSitemapPathSource>());
        return services;
    }
}
