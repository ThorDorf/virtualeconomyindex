using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>Registers the style guide; found by assembly scanning, so no central list is edited.</summary>
public sealed class StyleGuideModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStyleGuide(configuration);
    }
}
