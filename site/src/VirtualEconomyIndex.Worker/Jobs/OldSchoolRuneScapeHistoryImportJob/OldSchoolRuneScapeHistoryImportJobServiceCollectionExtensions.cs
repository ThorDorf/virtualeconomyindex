using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;

public static class OldSchoolRuneScapeHistoryImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="OldSchoolRuneScapeHistoryImportJob"/>, its store and its options. The item client registers itself with the connector.</summary>
    public static IServiceCollection AddOldSchoolRuneScapeHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<OldSchoolRuneScapeHistoryImportJobOptions>()
            .Bind(configuration.GetSection(OldSchoolRuneScapeHistoryImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<OldSchoolRuneScapeHistoryImportStore>();
        services.AddBackgroundJob<OldSchoolRuneScapeHistoryImportJob>();
        return services;
    }
}
