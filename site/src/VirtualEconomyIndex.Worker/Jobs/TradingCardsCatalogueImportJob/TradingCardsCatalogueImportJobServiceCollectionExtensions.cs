using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

public static class TradingCardsCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers the card import of every card game and its options. The snapshots register themselves with the connectors.</summary>
    public static IServiceCollection AddTradingCardsCatalogueImportJobs(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddExchangeCatalogueWriter();
        services.AddImportJob<PokemonCardsCatalogueImportJob>(configuration, TcgCsvConnector.StaticConnectorName, "PokemonCards");
        services.AddImportJob<YuGiOhCardsCatalogueImportJob>(configuration, TcgCsvYuGiOhConnector.StaticConnectorName, "YuGiOhCards");
        return services;
    }

    private static void AddImportJob<TJob>(this IServiceCollection services, IConfiguration configuration, string connectorName, string sectionName)
        where TJob : TradingCardsCatalogueImportJobBase
    {
        services
            .AddOptions<TradingCardsCatalogueImportJobOptions>(connectorName)
            .Bind(configuration.GetSection($"CatalogueImport:{sectionName}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddBackgroundJob<TJob>();
    }
}
