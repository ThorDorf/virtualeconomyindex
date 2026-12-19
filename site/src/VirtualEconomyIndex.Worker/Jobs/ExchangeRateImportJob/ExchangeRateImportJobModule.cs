using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

/// <summary>Registers the two exchange-rate import jobs; found by assembly scanning.</summary>
public sealed class ExchangeRateImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddExchangeRateImportJob(configuration);
    }
}
