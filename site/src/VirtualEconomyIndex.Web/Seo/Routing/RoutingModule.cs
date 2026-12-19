using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Routing;

/// <summary>Registers the game slug route constraint and its cache.</summary>
public sealed class RoutingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoRouting(configuration);
    }
}
