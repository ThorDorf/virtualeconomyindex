using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

/// <summary>Abstract, so discovery must skip it.</summary>
public abstract class DiscoveryFixtureAbstractModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton(new DiscoveryFixtureRegistration(GetType()));
    }
}
