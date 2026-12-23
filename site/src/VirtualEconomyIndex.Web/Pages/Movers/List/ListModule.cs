using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>Registers the movers pages (WEB-032).</summary>
public sealed class ListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMoversList(configuration);
    }
}
