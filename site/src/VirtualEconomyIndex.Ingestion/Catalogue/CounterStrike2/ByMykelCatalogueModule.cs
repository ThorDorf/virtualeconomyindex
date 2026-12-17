using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>Registers the ByMykel catalogue source client; found by assembly scanning.</summary>
public sealed class ByMykelCatalogueModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddByMykelCatalogue(configuration);
    }
}
