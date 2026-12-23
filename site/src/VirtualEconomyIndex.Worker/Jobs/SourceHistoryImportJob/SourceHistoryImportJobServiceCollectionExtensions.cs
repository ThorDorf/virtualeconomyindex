using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

public static class SourceHistoryImportJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="SourceHistoryImportJob"/> with its store and the source history writer, and binds
    /// <c>SourceHistoryImport</c>. The history clients register themselves. The schedule is <c>Jobs:SourceHistoryImportJob</c>.
    /// </summary>
    public static IServiceCollection AddSourceHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SourceHistoryImportJobOptions>()
            .Bind(configuration.GetSection(SourceHistoryImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<ISourceHistoryImportStore, SourceHistoryImportStore>();
        services.AddBackgroundJob<SourceHistoryImportJob>();
        return services;
    }
}
