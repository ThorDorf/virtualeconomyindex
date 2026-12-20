using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

public static class DataQualityMonitorJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="DataQualityMonitorJob"/>, its checks and its read-only store, and binds <c>DataQuality</c>,
    /// <c>Freshness:StaleAfterMinutes</c> and <c>ReferencePrice</c>. The schedule is <c>Jobs:DataQualityMonitorJob</c>.
    /// </summary>
    public static IServiceCollection AddDataQualityMonitorJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DataQualityMonitorJobOptions>()
            .Bind(configuration.GetSection(DataQualityMonitorJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<DataQualityFreshnessOptions>()
            .Bind(configuration.GetSection(DataQualityFreshnessOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<ReferencePriceJobOptions>()
            .Bind(configuration.GetSection(ReferencePriceJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IDataQualityStore, DataQualityStore>();
        services.TryAddScoped<IEnabledConnectorSource, EnabledConnectorSource>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataQualityCheck, StaleConnectorCheck>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataQualityCheck, FreshSummariesCheck>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataQualityCheck, IngestionOutlierCheck>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataQualityCheck, ReferenceOutlierCheck>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataQualityCheck, UnmatchedNamesCheck>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataQualityCheck, JobFailureCheck>());
        services.AddBackgroundJob<DataQualityMonitorJob>();
        return services;
    }
}
