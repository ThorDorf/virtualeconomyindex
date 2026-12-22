using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>Registers the card imports; found by assembly scanning.</summary>
public sealed class TradingCardsCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddTradingCardsCatalogueImportJobs(configuration);
    }
}
