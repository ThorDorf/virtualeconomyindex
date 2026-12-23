using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Warframe;

/// <summary>Registers the three jobs of Warframe; found by assembly scanning. The client registers itself with the connector.</summary>
public sealed class WarframeJobsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<WarframeJobsOptions>()
            .Bind(configuration.GetSection(WarframeJobsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddExchangeCatalogueWriter();
        services.AddSourceHistoryWriter(configuration);
        services.AddBackgroundJob<WarframeCatalogueImportJob>();
        services.AddBackgroundJob<WarframeSetPartsImportJob>();
        services.AddBackgroundJob<WarframeHistoryImportJob>();
    }
}
