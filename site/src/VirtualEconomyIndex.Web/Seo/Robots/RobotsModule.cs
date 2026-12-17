using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Robots;

/// <summary>Registers the <c>robots.txt</c> options, writer and the forced no-index middleware.</summary>
public sealed class RobotsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddRobots(configuration);
    }
}
