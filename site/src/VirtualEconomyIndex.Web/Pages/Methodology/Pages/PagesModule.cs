using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary>Registers the methodology hub and metric pages (WEB-012).</summary>
public sealed class PagesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMethodologyPages();
    }
}
