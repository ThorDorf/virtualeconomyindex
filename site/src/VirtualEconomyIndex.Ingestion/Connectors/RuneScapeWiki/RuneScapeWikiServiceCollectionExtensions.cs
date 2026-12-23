using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

public static class RuneScapeWikiServiceCollectionExtensions
{
    public static IServiceCollection AddRuneScapeWikiConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<RuneScapeWikiConnector>(configuration);
        services.AddMarketplaceConnector<RuneScape3WikiConnector>(configuration);
        services.TryAddSingleton<IRuneScapeWikiItemClient, RuneScapeWikiItemClient>();

        foreach (var connectorName in new[] { RuneScapeWikiConnector.StaticConnectorName, RuneScape3WikiConnector.StaticConnectorName })
        {
            services.AddOptions<RuneScapeWikiOptions>(connectorName)
                .Bind(configuration.GetSection($"Connectors:{connectorName}"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        }

        return services;
    }
}
