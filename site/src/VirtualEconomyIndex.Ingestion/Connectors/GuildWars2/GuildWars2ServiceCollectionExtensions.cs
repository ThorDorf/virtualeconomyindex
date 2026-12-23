using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;

public static class GuildWars2ServiceCollectionExtensions
{
    public static IServiceCollection AddGuildWars2Connector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<GuildWars2Connector>(configuration);
        services.AddConnectorHttpClient(configuration, GuildWars2Client.HistoryClientName);
        services.TryAddSingleton<GuildWars2Client>();
        services.AddOptions<GuildWars2Options>()
            .Bind(configuration.GetSection(GuildWars2Options.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
