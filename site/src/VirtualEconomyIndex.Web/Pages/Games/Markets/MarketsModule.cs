using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>Registers the Markets page of a game: its options, its reader and the entries that lead to it.</summary>
public sealed class MarketsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<MarketsOptions>()
            .Bind(configuration.GetSection(MarketsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.AddPriceGapQuery(configuration);
        services.AddMarketplaceComparisonQuery(configuration);
        services.TryAddScoped<MarketsReader>();
        services.TryAddScoped<MoneyReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, MarketsNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, MarketsSitemapPathSource>());
    }
}
