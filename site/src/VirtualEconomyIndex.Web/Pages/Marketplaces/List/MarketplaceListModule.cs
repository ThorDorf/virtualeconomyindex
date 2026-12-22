using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.List;

/// <summary>Registers the marketplace list page (task WEB-035).</summary>
public sealed class MarketplaceListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.AddMarketplaceListQuery(configuration);
        services.AddScoped<INavigationEntryProvider, MarketplacesNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, MarketplacesStaticSitemapPathSource>();
    }
}
