using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>Registers the canonical path resolver and its middleware.</summary>
public sealed class NormalisationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddUrlNormalisation();
    }
}
