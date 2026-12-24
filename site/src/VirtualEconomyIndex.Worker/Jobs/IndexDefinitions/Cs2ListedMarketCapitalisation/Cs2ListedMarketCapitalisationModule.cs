using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.Cs2ListedMarketCapitalisation;

/// <summary>Registers the value provider of the CS2 listed market capitalisation; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class Cs2ListedMarketCapitalisationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCs2ListedMarketCapitalisation(configuration);
    }
}
