using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

public static class ConnectorHealthRecorderServiceCollectionExtensions
{
    public static IServiceCollection AddConnectorHealthRecorder(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ConnectorPauseRegistry>();
        services.TryAddSingleton<IConnectorHealthRecorder, ConnectorHealthRecorder>();
        return services;
    }
}
