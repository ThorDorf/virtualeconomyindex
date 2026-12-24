using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

public static class PathOfExileHistoryImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PathOfExileHistoryImportJob"/> and its options. The exchange client registers itself with the connector.</summary>
    public static IServiceCollection AddPathOfExileHistoryImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddImportJob<PathOfExileHistoryImportJob>(configuration, PathOfExileConnector.StaticConnectorName);

    /// <summary>Registers <see cref="PathOfExile2HistoryImportJob"/> and its options.</summary>
    public static IServiceCollection AddPathOfExile2HistoryImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddImportJob<PathOfExile2HistoryImportJob>(configuration, PathOfExile2Connector.StaticConnectorName);

    private static IServiceCollection AddImportJob<TJob>(this IServiceCollection services, IConfiguration configuration, string connectorName)
        where TJob : PathOfExileHistoryImportJobBase
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PathOfExileHistoryImportJobOptions>(connectorName)
            .Bind(configuration.GetSection($"HistoryImport:{connectorName}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<CollectedHistoryStore>();
        services.TryAddScoped<PathOfExileGraphs>();
        services.AddBackgroundJob<TJob>();
        return services;
    }
}
