using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GuildWars2;

/// <summary>Registers the two jobs of Guild Wars 2; found by assembly scanning. The client registers itself with the connector.</summary>
public sealed class GuildWars2JobsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<GuildWars2CatalogueImportJobOptions>()
            .Bind(configuration.GetSection(GuildWars2CatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddExchangeCatalogueWriter();
        services.AddBackgroundJob<GuildWars2CatalogueImportJob>();

        services.AddDailySeriesImport(configuration, GuildWars2Connector.StaticConnectorName);
        services.AddBackgroundJob<GuildWars2HistoryImportJob>();
    }
}
