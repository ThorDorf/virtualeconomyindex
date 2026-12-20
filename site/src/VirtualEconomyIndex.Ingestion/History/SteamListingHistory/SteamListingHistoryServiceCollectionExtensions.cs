using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

public static class SteamListingHistoryServiceCollectionExtensions
{
    public static IServiceCollection AddSteamListingHistoryClient(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSourceHistoryClient<SteamListingHistoryClient>(configuration);

        // The shared pipeline's primary handler keeps a cookie container. Steam sets a session cookie on every page,
        // and this client must never send one (decision DATA-4), so the primary handler is replaced here: the last
        // registration wins, the shared delegating handlers stay.
        services.AddHttpClient(SteamListingHistoryClient.StaticConnectorName)
            .ConfigurePrimaryHttpMessageHandler(SteamListingHistoryClient.CreatePrimaryHandler);
        return services;
    }
}
