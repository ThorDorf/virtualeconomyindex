using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

public static class TcgCsvServiceCollectionExtensions
{
    /// <summary>Registers the connector, its snapshot and the archive client. The folder is resolved only when a poll runs, as for Scryfall.</summary>
    public static IServiceCollection AddTcgCsvConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<TcgCsvOptions>()
            .Bind(configuration.GetSection(TcgCsvOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<TcgCsvSnapshot>();
        services.TryAddSingleton<ITcgCsvArchiveClient, TcgCsvArchiveClient>();
        services.TryAddSingleton(serviceProvider => ActivatorUtilities.CreateInstance<TcgCsvConnector>(
            serviceProvider,
            new Lazy<TcgCsvSnapshot>(() => serviceProvider.GetRequiredService<TcgCsvSnapshot>())));
        services.AddMarketplaceConnector<TcgCsvConnector>(configuration);
        services.AddHttpClient(TcgCsvArchiveClient.HttpClientName, (serviceProvider, client) =>
        {
            client.BaseAddress = new Uri(serviceProvider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get(TcgCsvConnector.StaticConnectorName).BaseAddress, UriKind.Absolute);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", serviceProvider.GetRequiredService<IOptions<IngestionOptions>>().Value.UserAgent);
        });
        return services;
    }
}
