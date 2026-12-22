using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>Registers the page "What moved today".</summary>
public sealed class MoversOverviewModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMoversList(configuration);
        services.AddMoversOverviewQuery(configuration);
        services.TryAddScoped<MarketMapBuilder>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, MoversOverviewNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, MoversOverviewSitemapPathSource>());
    }
}
