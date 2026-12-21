using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob;

/// <summary>Registers <see cref="ExchangeRateHistoryImportJob"/>; found by assembly scanning.</summary>
public sealed class ExchangeRateHistoryImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddExchangeRateHistoryImportJob(configuration);
    }
}
