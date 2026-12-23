using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

/// <summary>Registers the dispatch job; found by assembly scanning.</summary>
public sealed class DistributionDispatchModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDistributionDispatch();
    }
}
