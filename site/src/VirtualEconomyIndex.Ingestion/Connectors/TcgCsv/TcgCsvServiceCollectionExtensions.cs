using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

public static class TcgCsvServiceCollectionExtensions
{
    /// <summary>Registers the connector of every card game and the archive they share.</summary>
    public static IServiceCollection AddTcgCsvConnectors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddCardConnector<TcgCsvConnector>(configuration);
        services.AddCardConnector<TcgCsvYuGiOhConnector>(configuration);

        services.AddOptions<TcgCsvArchiveOptions>()
            .Bind(configuration.GetSection(TcgCsvArchiveOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<ITcgCsvArchiveClient, TcgCsvArchiveClient>();
        services.AddHttpClient(TcgCsvArchiveClient.HttpClientName, (serviceProvider, client) =>
        {
            client.BaseAddress = new Uri(serviceProvider.GetRequiredService<IOptions<TcgCsvArchiveOptions>>().Value.BaseAddress, UriKind.Absolute);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", serviceProvider.GetRequiredService<IOptions<IngestionOptions>>().Value.UserAgent);
        });
        return services;
    }

    /// <summary>One card game: its options and its snapshot under the connector name. The folder is resolved only when a poll runs, as for Scryfall.</summary>
    private static void AddCardConnector<TConnector>(this IServiceCollection services, IConfiguration configuration)
        where TConnector : TcgCsvCardConnector, INamedConnector
    {
        string name = TConnector.StaticConnectorName;
        services.AddOptions<TcgCsvOptions>(name)
            .Bind(configuration.GetSection($"Connectors:{name}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddKeyedSingleton(name, (serviceProvider, _) => new TcgCsvSnapshot(name, serviceProvider.GetRequiredService<IConnectorDataDirectory>()));
        services.TryAddSingleton(serviceProvider => ActivatorUtilities.CreateInstance<TConnector>(
            serviceProvider,
            new Lazy<TcgCsvSnapshot>(() => serviceProvider.GetRequiredKeyedService<TcgCsvSnapshot>(name))));
        services.AddMarketplaceConnector<TConnector>(configuration);
    }
}
