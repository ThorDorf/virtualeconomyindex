using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsHistoryImportJob;

/// <summary>Registers <see cref="TradingCardsHistoryImportJob"/>; found by assembly scanning.</summary>
public sealed class TradingCardsHistoryImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddTradingCardsHistoryImportJob(configuration);
    }
}
