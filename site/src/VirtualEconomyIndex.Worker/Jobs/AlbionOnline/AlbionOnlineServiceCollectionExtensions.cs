using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.AlbionOnline;

public static class AlbionOnlineServiceCollectionExtensions
{
    /// <summary>Registers the item list and the history import of Albion Online. The readers register themselves with the connectors.</summary>
    public static IServiceCollection AddAlbionOnlineJobs(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AlbionOnlineOptions>()
            .Bind(configuration.GetSection(AlbionOnlineOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddExchangeCatalogueWriter();
        services.AddDailySeriesImport(configuration, AlbionOnlineHistoryImportJob.ImportName);
        services.AddBackgroundJob<AlbionOnlineCatalogueImportJob>();
        services.AddBackgroundJob<AlbionOnlineHistoryImportJob>();
        return services;
    }
}
