using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

/// <summary>Has no public parameterless constructor, so discovery must skip it.</summary>
public sealed class DiscoveryFixtureWithoutParameterlessConstructorModule(string name) : IFeatureModule
{
    public string Name { get; } = name;

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton(new DiscoveryFixtureRegistration(GetType()));
    }
}
