using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>Registers the case page (task WEB-027).</summary>
public sealed class CaseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContainersCase(configuration);
    }
}
