using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Pricing.PriceConfirmation;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

public static class HubServiceCollectionExtensions
{
    /// <summary>Registers the game hub's options, chart data, navigation and sitemap entries (task WEB-017).</summary>
    public static IServiceCollection AddGamesHub(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<GameHubOptions>()
            .Bind(configuration.GetSection(GameHubOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddPriceConfirmation(configuration);
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IndexChartDataFactory>();
        services.TryAddScoped<MarketMapBuilder>();
        services.TryAddScoped<GameDeckBuilder>();
        services.TryAddScoped<GameHubMoreBuilder>();
        services.AddScoped<INavigationEntryProvider, GameHubNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, GameHubStaticSitemapPathSource>();
        return services;
    }
}
