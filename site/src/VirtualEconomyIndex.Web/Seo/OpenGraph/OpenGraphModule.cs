using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.OpenGraph;

/// <summary>Registers the Open Graph and social card head contributor.</summary>
public sealed class OpenGraphModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOpenGraph(configuration);
    }
}
