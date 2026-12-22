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
        services.TryAddSingleton<IRuneScapeWikiItemClient, RuneScapeWikiItemClient>();

        services.AddOptions<RuneScapeWikiOptions>()
            .Bind(configuration.GetSection(RuneScapeWikiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
