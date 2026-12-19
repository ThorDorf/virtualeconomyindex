using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

public static class ConnectorPollingJobServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="ConnectorPollingOptions"/> from section <c>ConnectorPolling</c> and registers
    /// <see cref="ConnectorPollingJobSource"/>, which creates one <see cref="ConnectorPollingJob"/> per registered connector.
    /// The matcher, the observation change writer and the health recorder are registered by their own modules; the schedule
    /// of each job is <c>Jobs:ConnectorPollingJob:&lt;ConnectorName&gt;</c> in the connector's fragment.
    /// </summary>
    public static IServiceCollection AddConnectorPollingJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ConnectorPollingOptions>()
            .Bind(configuration.GetSection(ConnectorPollingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddBackgroundJobSource<ConnectorPollingJobSource>();
        return services;
    }
}
