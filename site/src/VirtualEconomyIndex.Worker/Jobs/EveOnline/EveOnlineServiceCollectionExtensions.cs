using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.EveOnline;

public static class EveOnlineServiceCollectionExtensions
{
    /// <summary>Registers the item list and the history import of EVE Online. The readers register themselves with the connectors.</summary>
    public static IServiceCollection AddEveOnlineJobs(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<EveOnlineOptions>()
            .Bind(configuration.GetSection(EveOnlineOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddExchangeCatalogueWriter();
        services.AddDailySeriesImport(configuration, EveOnlineHistoryImportJob.ImportName);
        services.AddBackgroundJob<EveOnlineCatalogueImportJob>();
        services.AddBackgroundJob<EveOnlineHistoryImportJob>();
        return services;
    }
}
