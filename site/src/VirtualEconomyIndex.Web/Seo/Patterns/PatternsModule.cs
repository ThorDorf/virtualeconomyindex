using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>Registers the title, description, heading and image alternative text builders.</summary>
public sealed class PatternsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoPatterns(configuration);
    }
}
