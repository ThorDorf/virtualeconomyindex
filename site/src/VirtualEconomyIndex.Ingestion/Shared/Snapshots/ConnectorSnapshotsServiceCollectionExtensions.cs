using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Ingestion.Shared;

public static class ConnectorSnapshotsServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="ConnectorStorageOptions"/> from the section <c>Storage</c> and registers the singleton
    /// <see cref="IConnectorDataDirectory"/>, which gives each connector that prepares its snapshot in steps its own folder.
    /// </summary>
    public static IServiceCollection AddConnectorSnapshots(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ConnectorStorageOptions>()
            .Bind(configuration.GetSection(ConnectorStorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<IConnectorDataDirectory, ConnectorDataDirectory>();
        return services;
    }
}
