using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

/// <summary>Registers the About and Contact pages (WEB-010).</summary>
public sealed class AboutModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCompanyAbout();
    }
}
