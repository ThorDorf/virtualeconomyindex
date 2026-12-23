using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Company.Press;

/// <summary>Registers the press page and the press notes (WEB-051).</summary>
public sealed class PressModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCompanyPress();
    }
}
