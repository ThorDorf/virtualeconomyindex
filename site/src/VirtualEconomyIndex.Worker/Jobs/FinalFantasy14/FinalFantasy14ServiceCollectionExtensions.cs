using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.FinalFantasy14;

public static class FinalFantasy14ServiceCollectionExtensions
{
    /// <summary>Registers the item list and the history import of Final Fantasy XIV. The readers register themselves with the connectors.</summary>
    public static IServiceCollection AddFinalFantasy14Jobs(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<FinalFantasy14Options>()
            .Bind(configuration.GetSection(FinalFantasy14Options.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddExchangeCatalogueWriter();
        services.AddDailySeriesImport(configuration, FinalFantasy14HistoryImportJob.ImportName);
        services.AddBackgroundJob<FinalFantasy14CatalogueImportJob>();
        services.AddBackgroundJob<FinalFantasy14HistoryImportJob>();
        return services;
    }
}
