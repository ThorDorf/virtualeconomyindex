using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Collections.List;

/// <summary>Registers the collection list page (task WEB-030).</summary>
public sealed class CollectionListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.AddCollectionListQuery(configuration);
        services.AddScoped<INavigationEntryProvider, CollectionsNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, CollectionsStaticSitemapPathSource>();
    }
}
