using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

public static class WatchlistServiceCollectionExtensions
{
    /// <summary>Registers the options, the query and the builder of the watchlist page.</summary>
    public static IServiceCollection AddWatchlistPage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<WatchlistOptions>()
            .Bind(configuration.GetSection(WatchlistOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddWatchedItemsQuery(configuration);
        services.TryAddScoped<WatchlistViewBuilder>();
        return services;
    }
}
