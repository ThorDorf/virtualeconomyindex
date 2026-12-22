using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>Registers the index list page (task WEB-039).</summary>
public sealed class IndexListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.AddIndexListQuery(configuration);
        services.AddScoped<INavigationEntryProvider, IndexesNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, IndexesStaticSitemapPathSource>();
    }
}
