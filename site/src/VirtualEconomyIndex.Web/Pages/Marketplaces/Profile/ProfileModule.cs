using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>Registers the marketplace profile page (task WEB-036).</summary>
public sealed class ProfileModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMarketplacesProfile(configuration);
    }
}
