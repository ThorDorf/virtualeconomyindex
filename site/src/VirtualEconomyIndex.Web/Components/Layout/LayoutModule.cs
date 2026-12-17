using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>Registers the services of the shared layout; found by assembly scanning, so no central list is edited.</summary>
public sealed class LayoutModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLayout(configuration);
    }
}
