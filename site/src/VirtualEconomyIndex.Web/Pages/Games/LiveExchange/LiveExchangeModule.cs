using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>Registers "The Grand Exchange, right now": its options, the feed, the band on the hub and the entries that lead to it.</summary>
public sealed class LiveExchangeModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<LiveExchangeOptions>()
            .Bind(configuration.GetSection(LiveExchangeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.TryAddSingleton<LiveExchangeFeed>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, LiveExchangeSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<HomePageContext>, HomeLiveSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, LiveExchangeNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, LiveExchangeSitemapPathSource>());
    }
}
