using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>Registers the European Central Bank rate client; found by assembly scanning.</summary>
public sealed class EuropeanCentralBankModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddEuropeanCentralBank(configuration);
    }
}
