using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.Navigation;

public sealed class NavigationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddNavigation(configuration);
    }
}
