using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Data.Composition;

/// <summary>
/// Registers the services of one feature. The host finds every implementation by assembly scanning
/// (<see cref="ModuleDiscovery"/>), so a feature registers itself by adding this class to its own folder.
/// Implementations need a public parameterless constructor and must not depend on registration order.
/// </summary>
public interface IFeatureModule
{
    void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment);
}
