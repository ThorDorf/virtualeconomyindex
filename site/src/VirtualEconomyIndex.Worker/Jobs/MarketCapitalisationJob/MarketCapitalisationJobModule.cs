using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>Registers <see cref="MarketCapitalisationJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class MarketCapitalisationJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMarketCapitalisationJob(configuration);
    }
}
